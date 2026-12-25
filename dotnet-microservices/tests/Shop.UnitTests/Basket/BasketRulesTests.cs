using Shop.Basket.Domain;
using Shop.BuildingBlocks.Clients;

namespace Shop.UnitTests.Basket;

public class BasketRulesTests
{
    private static readonly Guid A = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = Guid.Parse("00000000-0000-0000-0000-00000000000b");

    private static CatalogProduct P(Guid id, string name, long cents, int available = 10) => new(id, "s", name, cents, available);

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(99, false)]
    [InlineData(100, true)]
    [InlineData(-1, true)]
    public void ValidateQuantity(int q, bool invalid) => Assert.Equal(invalid, BasketRules.ValidateQuantity(q) is not null);

    [Fact]
    public void BuildView_SumsLines_InCents_WithoutFloatingPointError()
    {
        var view = BasketRules.BuildView(
            new Dictionary<Guid, int> { [A] = 3, [B] = 1 },
            new Dictionary<Guid, CatalogProduct> { [A] = P(A, "a", 10), [B] = P(B, "b", 20) });

        Assert.False(view.Degraded);
        Assert.Equal(0.5m, view.Total);          // 3 * 0.10 + 0.20
        Assert.Equal(0.3m, view.Lines[0].LineTotal);
        Assert.Equal(["a", "b"], view.Lines.Select(l => l.Name));
    }

    [Fact]
    public void BuildView_SkipsProductsRemovedFromCatalog()
    {
        var view = BasketRules.BuildView(new Dictionary<Guid, int> { [A] = 1, [B] = 2 },
            new Dictionary<Guid, CatalogProduct> { [B] = P(B, "b", 100) });

        Assert.Equal([B], view.Lines.Select(l => l.ProductId));
        Assert.Equal(2m, view.Total);
    }

    [Fact]
    public void BuildView_WhenCatalogUnavailable_IsDegraded_WithoutPrices()
    {
        var view = BasketRules.BuildView(new Dictionary<Guid, int> { [A] = 2 }, null);

        Assert.True(view.Degraded);
        Assert.Equal(0m, view.Total);
        var line = Assert.Single(view.Lines);
        Assert.Equal(2, line.Quantity);
        Assert.Null(line.UnitPrice);
    }

    [Fact]
    public void BuildView_Empty()
    {
        var view = BasketRules.BuildView(new Dictionary<Guid, int>(), new Dictionary<Guid, CatalogProduct>());
        Assert.Empty(view.Lines);
        Assert.Equal(0m, view.Total);
    }

    [Fact]
    public void BuildView_Overflow_Throws() =>
        Assert.Throws<OverflowException>(() => BasketRules.BuildView(new Dictionary<Guid, int> { [A] = 99 },
            new Dictionary<Guid, CatalogProduct> { [A] = P(A, "a", long.MaxValue / 10) }));
}
