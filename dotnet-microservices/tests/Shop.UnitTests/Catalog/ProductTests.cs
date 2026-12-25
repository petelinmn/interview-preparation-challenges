using Shop.Catalog.Domain;

namespace Shop.UnitTests.Catalog;

public class ProductTests
{
    private static Product New(int stock = 10, int reserved = 0) =>
        new() { Id = Guid.NewGuid(), Sku = "A", Name = "A", PriceCents = 100, Stock = stock, Reserved = reserved, Version = 1 };

    [Fact]
    public void Available_IsStockMinusReserved() => Assert.Equal(7, New(10, 3).Available);

    [Fact]
    public void TryReserve_Succeeds_AndBumpsVersion()
    {
        var p = New();
        Assert.True(p.TryReserve(4));
        Assert.Equal(4, p.Reserved);
        Assert.Equal(6, p.Available);
        Assert.Equal(2, p.Version);
    }

    [Fact]
    public void TryReserve_ExactlyAvailable_IsAllowed()
    {
        var p = New(5);
        Assert.True(p.TryReserve(5));
        Assert.Equal(0, p.Available);
    }

    [Fact]
    public void TryReserve_MoreThanAvailable_ChangesNothing()
    {
        var p = New(5, 2);
        Assert.False(p.TryReserve(4));
        Assert.Equal(2, p.Reserved);
        Assert.Equal(1, p.Version);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void TryReserve_NonPositive_Throws(int q) => Assert.Throws<ArgumentOutOfRangeException>(() => New().TryReserve(q));

    [Fact]
    public void Release_ReturnsToAvailable()
    {
        var p = New(10, 4);
        p.Release(3);
        Assert.Equal(1, p.Reserved);
        Assert.Equal(9, p.Available);
    }

    [Fact]
    public void Release_MoreThanReserved_Throws() =>
        Assert.Throws<InvalidOperationException>(() => New(10, 2).Release(3));

    [Fact]
    public void CommitReservation_DecreasesStockAndReserved()
    {
        var p = New(10, 4);
        p.CommitReservation(4);
        Assert.Equal(6, p.Stock);
        Assert.Equal(0, p.Reserved);
        Assert.Equal(6, p.Available);
    }

    [Fact]
    public void CommitReservation_MoreThanReserved_Throws() =>
        Assert.Throws<InvalidOperationException>(() => New(10, 2).CommitReservation(3));

    [Fact]
    public void ToEvent_CarriesAvailableAndVersion()
    {
        var p = New(10, 3);
        var e = p.ToEvent();
        Assert.Equal(7, e.Available);
        Assert.Equal(p.Version, e.Version);
        Assert.Equal(p.Id, e.ProductId);
    }
}
