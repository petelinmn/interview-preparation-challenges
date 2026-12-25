using Shop.Catalog.Domain;
using Shop.Contracts.Messages;

namespace Shop.UnitTests.Catalog;

public class StockLinesTests
{
    private static readonly Guid A = Guid.Parse("00000000-0000-0000-0000-00000000000a");
    private static readonly Guid B = Guid.Parse("00000000-0000-0000-0000-00000000000b");

    [Fact]
    public void Merge_SumsDuplicates_AndOrdersById()
    {
        var merged = StockLines.Merge([new(B, 1, 10), new(A, 2, 10), new(B, 4, 10)]);
        Assert.Equal([(A, 2), (B, 5)], merged);
    }

    [Fact]
    public void Merge_Empty_IsEmpty() => Assert.Empty(StockLines.Merge([]));

    [Theory]
    [InlineData(0)]
    [InlineData(-3)]
    public void Merge_NonPositiveQuantity_Throws(int q) =>
        Assert.Throws<ArgumentException>(() => StockLines.Merge([new OrderLine(A, q, 1)]));

    [Fact]
    public void Merge_Overflow_Throws() =>
        Assert.Throws<OverflowException>(() => StockLines.Merge([new(A, int.MaxValue, 1), new(A, 1, 1)]));
}
