using Microsoft.AspNetCore.Http.HttpResults;
using Shop.Basket.Data;
using Shop.Basket.Domain;
using Shop.BuildingBlocks.Clients;
using Shop.BuildingBlocks.Security;

namespace Shop.Basket.Features;

public sealed record SetQuantityRequest(int Quantity);

public static class BasketEndpoints
{
    public static void MapBasketEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/basket").RequireAuthorization();

        g.MapGet("/", async (System.Security.Claims.ClaimsPrincipal user, IBasketStore store, ICatalogClient catalog,
            CancellationToken ct) =>
        {
            var lines = await store.GetAsync(user.GetUserId());
            IReadOnlyDictionary<Guid, CatalogProduct>? products = null;
            try
            {
                products = await catalog.GetProductsAsync(lines.Keys, ct);
            }
            catch (DownstreamUnavailableException)
            {
                // Каталог недоступен: корзину всё равно показываем, но без цен (деградация вместо ошибки).
            }

            return BasketRules.BuildView(lines, products);
        });

        g.MapPut("/items/{productId:guid}", async Task<Results<NoContent, NotFound<string>, Conflict<string>, ValidationProblem, StatusCodeHttpResult>> (
            Guid productId, SetQuantityRequest req, System.Security.Claims.ClaimsPrincipal user, IBasketStore store,
            ICatalogClient catalog, CancellationToken ct) =>
        {
            var userId = user.GetUserId();
            if (BasketRules.ValidateQuantity(req.Quantity) is { } error)
                return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["quantity"] = [error] });

            if (req.Quantity == 0)
            {
                await store.RemoveAsync(userId, productId);
                return TypedResults.NoContent();
            }

            IReadOnlyDictionary<Guid, CatalogProduct> products;
            try
            {
                products = await catalog.GetProductsAsync([productId], ct);
            }
            catch (DownstreamUnavailableException)
            {
                return TypedResults.StatusCode(StatusCodes.Status503ServiceUnavailable);
            }

            if (!products.TryGetValue(productId, out var product))
                return TypedResults.NotFound($"Товар {productId} не найден");
            if (product.Available < req.Quantity)
                return TypedResults.Conflict($"Доступно только {product.Available}");

            var current = await store.GetAsync(userId);
            if (!current.ContainsKey(productId) && current.Count >= BasketRules.MaxLines)
                return TypedResults.Conflict($"В корзине не больше {BasketRules.MaxLines} позиций");

            await store.SetAsync(userId, productId, req.Quantity);
            return TypedResults.NoContent();
        });

        g.MapDelete("/items/{productId:guid}", async (Guid productId, System.Security.Claims.ClaimsPrincipal user, IBasketStore store) =>
        {
            await store.RemoveAsync(user.GetUserId(), productId);
            return Results.NoContent();
        });

        g.MapDelete("/", async (System.Security.Claims.ClaimsPrincipal user, IBasketStore store) =>
        {
            await store.ClearAsync(user.GetUserId());
            return Results.NoContent();
        });
    }
}
