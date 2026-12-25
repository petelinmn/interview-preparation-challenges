using System.Security.Claims;
using System.Text.Json;
using Shop.BuildingBlocks;
using Shop.BuildingBlocks.Security;

namespace Shop.Search.Features;

public static class SearchEndpoints
{
    public sealed record ProductHit(Guid ProductId, string Sku, string Name, string Description, decimal Price, int Available);

    public sealed record ProductPage(long Total, IReadOnlyList<ProductHit> Items);

    public static void MapSearchEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/search");

        // Каталог открыт всем: поиск товаров не требует входа.
        g.MapGet("/products", async (OpenSearchClient os, string? q, decimal? minPrice, decimal? maxPrice, bool? inStock,
            string? sort, int? skip, int? take, CancellationToken ct) =>
        {
            if (minPrice is < 0 || maxPrice is < 0 || (minPrice > maxPrice))
                return Results.Problem("Некорректный диапазон цены", statusCode: 400);

            var query = SearchQueries.Products(new ProductSearch(q,
                minPrice is { } a ? Money.ToCents(a) : null, maxPrice is { } b ? Money.ToCents(b) : null,
                inStock ?? false, skip ?? 0, take ?? 20, sort ?? "relevance"));

            var result = await os.SearchAsync(os.ProductsIndex, query, ct);
            var items = result.Items.Select(e => new ProductHit(
                e.GetProperty("productId").GetGuid(), e.GetProperty("sku").GetString()!, e.GetProperty("name").GetString()!,
                e.GetProperty("description").GetString() ?? "", Money.FromCents(e.GetProperty("priceCents").GetInt64()),
                e.GetProperty("available").GetInt32())).ToList();
            return Results.Ok(new ProductPage(result.Total, items));
        });

        // Заказы - только свои: userId берётся из токена, а не из параметров запроса.
        g.MapGet("/orders", async (ClaimsPrincipal user, OpenSearchClient os, string? status, int? skip, int? take, CancellationToken ct) =>
        {
            var result = await os.SearchAsync(os.OrdersIndex, SearchQueries.Orders(user.GetUserId(), status, skip ?? 0, take ?? 20), ct);
            var items = result.Items.Select(e => new
            {
                orderId = e.GetProperty("orderId").GetGuid(),
                status = e.GetProperty("status").GetString(),
                total = Money.FromCents(e.GetProperty("totalCents").GetInt64()),
                items = e.GetProperty("items"),
            }).ToList();
            return Results.Ok(new { total = result.Total, items });
        }).RequireAuthorization();
    }
}
