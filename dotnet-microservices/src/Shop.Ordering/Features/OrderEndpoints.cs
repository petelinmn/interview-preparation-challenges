using System.Security.Claims;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shop.BuildingBlocks;
using Shop.BuildingBlocks.Clients;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Contracts.Messages;
using Shop.Ordering.Data;
using Shop.Ordering.Domain;

namespace Shop.Ordering.Features;

public sealed record OrderItemDto(Guid ProductId, string Name, int Quantity, decimal UnitPrice);

public sealed record OrderDto(Guid Id, string Status, decimal Total, string? FailureReason, DateTimeOffset CreatedAt,
    IReadOnlyList<OrderItemDto> Items)
{
    public static OrderDto From(Order o) => new(o.Id, o.Status.ToString(), Money.FromCents(o.TotalCents), o.FailureReason, o.CreatedAt,
        o.Items.OrderBy(i => i.ProductId)
            .Select(i => new OrderItemDto(i.ProductId, i.ProductName, i.Quantity, Money.FromCents(i.UnitPriceCents))).ToList());
}

public sealed record OrderPage(IReadOnlyList<OrderDto> Items, int Total);

public static class OrderEndpoints
{
    public const string IdempotencyHeader = "Idempotency-Key";

    public static void MapOrderEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/orders").RequireAuthorization();

        g.MapPost("/", CreateAsync);
        g.MapGet("/", async (ClaimsPrincipal user, OrderingDb db, int? skip, int? take, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            var query = db.Orders.AsNoTracking().Where(o => o.UserId == userId);
            var items = await query.Include(o => o.Items).OrderByDescending(o => o.CreatedAt)
                .Skip(Math.Max(skip ?? 0, 0)).Take(Math.Clamp(take ?? 20, 1, 100)).ToListAsync(ct);
            return new OrderPage(items.Select(OrderDto.From).ToList(), await query.CountAsync(ct));
        });

        g.MapGet("/{id:guid}", async Task<Results<Ok<OrderDto>, NotFound>> (Guid id, ClaimsPrincipal user, OrderingDb db, CancellationToken ct) =>
        {
            var order = await db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.Id == id, ct);
            // Чужой заказ неотличим от несуществующего (не раскрываем факт его существования).
            if (order is null || (order.UserId != user.GetUserId() && !user.IsInRole(Roles.Admin)))
                return TypedResults.NotFound();
            return TypedResults.Ok(OrderDto.From(order));
        });

        g.MapPost("/{id:guid}/cancel", async Task<Results<Ok<OrderDto>, NotFound, Conflict<string>>> (
            Guid id, ClaimsPrincipal user, OrderingDb db, OrderSaga saga, TimeProvider time, CancellationToken ct) =>
        {
            Order? order = null;
            bool? cancelled = null;
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            order = await saga.LockAsync(id, ct);
            if (order is null || order.UserId != user.GetUserId())
                return TypedResults.NotFound();

            var outgoing = order.Cancel(time.GetUtcNow());
            cancelled = outgoing is not null;
            if (outgoing is not null)
                saga.ApplyTo(order, outgoing);
            await db.SaveChangesAsync(ct);
            await tx.CommitAsync(ct);

            return cancelled == true
                ? TypedResults.Ok(OrderDto.From(order))
                : TypedResults.Conflict($"Заказ в статусе {order.Status} отменить нельзя");
        });
    }

    private static async Task<IResult> CreateAsync(HttpContext http, ClaimsPrincipal user, OrderingDb db, IBasketClient basket,
        ICatalogClient catalog, TimeProvider time, ILogger<OrderSaga> log, CancellationToken ct)
    {
        var userId = user.GetUserId();
        var key = http.Request.Headers[IdempotencyHeader].FirstOrDefault();
        if (key is { Length: > 100 })
            return Results.Problem("Idempotency-Key длиннее 100 символов", statusCode: 400);

        // Повтор запроса с тем же ключом (сетевой сбой, двойной клик) возвращает уже созданный заказ, а не создаёт второй.
        if (key is not null && await FindByKeyAsync(db, userId, key, ct) is { } existing)
            return Results.Accepted($"/orders/{existing.Id}", OrderDto.From(existing));

        IReadOnlyDictionary<Guid, int> lines;
        IReadOnlyDictionary<Guid, CatalogProduct> products;
        try
        {
            lines = await basket.GetBasketAsync(userId, ct);
            if (lines.Count == 0)
            {
                // Пустая корзина при повторе с тем же ключом: параллельный запрос мог только что создать заказ и очистить корзину.
                if (key is not null && await FindByKeyAsync(db, userId, key, ct) is { } created)
                    return Results.Accepted($"/orders/{created.Id}", OrderDto.From(created));
                return Results.Problem("Корзина пуста", statusCode: 400);
            }
            products = await catalog.GetProductsAsync(lines.Keys, ct);
        }
        catch (DownstreamUnavailableException e)
        {
            log.LogWarning(e, "Не удалось собрать заказ");
            return Results.Problem($"Сервис {e.Service} временно недоступен", statusCode: 503);
        }

        var problems = new List<string>();
        foreach (var (productId, quantity) in lines)
        {
            if (!products.TryGetValue(productId, out var p))
                problems.Add($"Товар {productId} больше не продаётся");
            else if (p.Available < quantity)
                problems.Add($"«{p.Name}»: доступно {p.Available}, в корзине {quantity}");
        }

        if (problems.Count > 0)
            return Results.Conflict(new { error = "Нельзя оформить заказ", problems });

        var items = lines.Select(l => new OrderItem
        {
            ProductId = l.Key, ProductName = products[l.Key].Name, Quantity = l.Value, UnitPriceCents = products[l.Key].PriceCents,
        });
        var order = Order.Create(userId, items, time.GetUtcNow(), key);

        db.Orders.Add(order);
        db.EnqueueRabbit(new ReserveStock(order.Id, order.Lines));
        db.EnqueueKafka(Topics.OrderEvents, order.Id.ToString(), order.ToStatusEvent());
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException e) when (key is not null && e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // Параллельный запрос с тем же ключом успел раньше.
            db.ChangeTracker.Clear();
            var winner = await FindByKeyAsync(db, userId, key, ct);
            return Results.Accepted($"/orders/{winner!.Id}", OrderDto.From(winner));
        }

        // Корзину очищаем после фиксации заказа. Если очистка не удалась, заказ всё равно создан; корзину можно очистить позже.
        try { await basket.ClearBasketAsync(userId, ct); }
        catch (DownstreamUnavailableException e) { log.LogWarning(e, "Корзина пользователя {UserId} не очищена", userId); }

        return Results.Accepted($"/orders/{order.Id}", OrderDto.From(order));
    }

    private static Task<Order?> FindByKeyAsync(OrderingDb db, Guid userId, string key, CancellationToken ct) =>
        db.Orders.AsNoTracking().Include(o => o.Items).FirstOrDefaultAsync(o => o.UserId == userId && o.IdempotencyKey == key, ct);
}
