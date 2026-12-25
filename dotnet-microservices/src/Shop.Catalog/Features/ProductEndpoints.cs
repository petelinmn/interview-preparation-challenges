using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shop.BuildingBlocks;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Catalog.Data;
using Shop.Catalog.Domain;
using Shop.Contracts.Messages;

namespace Shop.Catalog.Features;

public sealed record CreateProductRequest(string Sku, string Name, string? Description, decimal Price, int Stock);

public sealed record UpdateProductRequest(string Name, string? Description, decimal Price, int Stock);

public sealed record ProductPage(IReadOnlyList<ProductDto> Items, int Total);

public static class ProductEndpoints
{
    public static void MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/products");

        g.MapGet("/", async (CatalogDb db, int? skip, int? take, CancellationToken ct) =>
        {
            var query = db.Products.AsNoTracking();
            var items = await query.OrderBy(p => p.Name).ThenBy(p => p.Id)
                .Skip(Math.Max(skip ?? 0, 0)).Take(Math.Clamp(take ?? 20, 1, 100)).ToListAsync(ct);
            return new ProductPage(items.Select(ProductDto.From).ToList(), await query.CountAsync(ct));
        });

        g.MapGet("/{id:guid}", async Task<Results<Ok<ProductDto>, NotFound>> (Guid id, CatalogDb db, ProductCache cache,
            CancellationToken ct) =>
        {
            if (await cache.GetAsync(id, ct) is { } cached)
                return TypedResults.Ok(cached);

            var product = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null)
                return TypedResults.NotFound();

            var dto = ProductDto.From(product);
            await cache.SetAsync(dto, ct);
            return TypedResults.Ok(dto);
        });

        g.MapPost("/", async Task<Results<Created<ProductDto>, ValidationProblem, Conflict<string>>> (
            CreateProductRequest req, CatalogDb db, CancellationToken ct) =>
        {
            var errors = ProductValidation.Validate(req.Sku, req.Name, req.Price, req.Stock);
            if (errors.Count > 0)
                return TypedResults.ValidationProblem(errors);

            var product = new Product
            {
                Id = Guid.CreateVersion7(), Sku = req.Sku.Trim(), Name = req.Name.Trim(),
                Description = req.Description ?? "", PriceCents = Money.ToCents(req.Price), Stock = req.Stock, Version = 1,
            };
            db.Products.Add(product);
            db.EnqueueKafka(Topics.ProductEvents, product.Id.ToString(), product.ToEvent());
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return TypedResults.Conflict($"Артикул {product.Sku} уже существует");
            }

            return TypedResults.Created($"/products/{product.Id}", ProductDto.From(product));
        }).RequireAuthorization(AuthExtensions.AdminPolicy);

        g.MapPut("/{id:guid}", async Task<Results<Ok<ProductDto>, NotFound, ValidationProblem>> (
            Guid id, UpdateProductRequest req, CatalogDb db, ProductCache cache, CancellationToken ct) =>
        {
            var errors = ProductValidation.Validate("-", req.Name, req.Price, req.Stock);
            if (errors.Count > 0)
                return TypedResults.ValidationProblem(errors);

            var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
            if (product is null)
                return TypedResults.NotFound();
            if (req.Stock < product.Reserved)
                return TypedResults.ValidationProblem(new Dictionary<string, string[]>
                    { ["stock"] = [$"Остаток не может быть меньше резерва ({product.Reserved})"] });

            product.Name = req.Name.Trim();
            product.Description = req.Description ?? "";
            product.PriceCents = Money.ToCents(req.Price);
            product.Stock = req.Stock;
            product.Version++;
            db.EnqueueKafka(Topics.ProductEvents, product.Id.ToString(), product.ToEvent());
            await db.SaveChangesAsync(ct);
            await cache.InvalidateAsync([id], ct);
            return TypedResults.Ok(ProductDto.From(product));
        }).RequireAuthorization(AuthExtensions.AdminPolicy);
    }
}
