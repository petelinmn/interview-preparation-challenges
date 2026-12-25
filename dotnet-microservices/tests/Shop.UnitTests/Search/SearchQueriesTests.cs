using System.Text.Json.Nodes;
using Shop.Search.Features;

namespace Shop.UnitTests.Search;

public class SearchQueriesTests
{
    private static JsonObject Build(string? q = null, long? min = null, long? max = null, bool stock = false,
        int skip = 0, int take = 20, string sort = "relevance") => SearchQueries.Products(new ProductSearch(q, min, max, stock, skip, take, sort));

    [Fact]
    public void NoText_UsesMatchAll_AndStableNameSort()
    {
        var body = Build();
        Assert.NotNull(body["query"]!["bool"]!["must"]![0]!["match_all"]);
        Assert.Equal("name.raw", body["sort"]![0]!.AsObject().First().Key);
        Assert.Equal("productId", body["sort"]![1]!.AsObject().First().Key);   // tie-breaker для устойчивой пагинации
    }

    [Fact]
    public void Text_BecomesFuzzyMultiMatch_SortedByScore()
    {
        var body = Build("  ноутбук ");
        var mm = body["query"]!["bool"]!["must"]![0]!["multi_match"]!;
        Assert.Equal("ноутбук", (string)mm["query"]!);
        Assert.Equal("AUTO", (string)mm["fuzziness"]!);
        Assert.Equal("_score", body["sort"]![0]!.AsObject().First().Key);
    }

    [Fact]
    public void PriceRange_AddsFilter_WithOnlyGivenBounds()
    {
        var range = Build(min: 1000)["query"]!["bool"]!["filter"]![0]!["range"]!["priceCents"]!;
        Assert.Equal(1000, (long)range["gte"]!);
        Assert.Null(range["lte"]);
    }

    [Fact]
    public void InStockOnly_AddsAvailabilityFilter() =>
        Assert.Equal(0, (int)Build(stock: true)["query"]!["bool"]!["filter"]![0]!["range"]!["available"]!["gt"]!);

    [Fact]
    public void NoFilters_EmptyFilterArray() =>
        Assert.Empty(Build()["query"]!["bool"]!["filter"]!.AsArray());

    [Theory]
    [InlineData(-5, 0, 1)]
    [InlineData(0, 0, 1)]
    [InlineData(10, 1000, 50)]
    public void Paging_IsClamped(int skip, int take, int expectedSize)
    {
        var body = Build(skip: skip, take: take);
        Assert.Equal(Math.Max(skip, 0), (int)body["from"]!);
        Assert.Equal(expectedSize, (int)body["size"]!);
    }

    [Theory]
    [InlineData("price_asc", "asc")]
    [InlineData("price_desc", "desc")]
    public void PriceSort(string sort, string direction) =>
        Assert.Equal(direction, (string)Build(sort: sort)["sort"]![0]!["priceCents"]!);

    [Fact]
    public void Orders_AlwaysFilteredByUser()
    {
        var user = Guid.NewGuid();
        var filter = SearchQueries.Orders(user, null, 0, 10)["query"]!["bool"]!["filter"]!.AsArray();
        Assert.Equal(user.ToString(), (string)filter[0]!["term"]!["userId"]!);
        Assert.Single(filter);
    }

    [Fact]
    public void Orders_WithStatus_AddsSecondFilter() =>
        Assert.Equal(2, SearchQueries.Orders(Guid.NewGuid(), "Confirmed", 0, 10)["query"]!["bool"]!["filter"]!.AsArray().Count);
}
