using Shop.Ordering.Features;

namespace Shop.UnitTests.Ordering;

public class SweeperOptionsTests
{
    [Fact]
    public void Defaults_GiveStockReservedMoreTimeThanPending()
    {
        var o = new SweeperOptions();
        // Оплата — внешний вызов с повторами, ей нужно больше времени, чем резервированию остатков.
        Assert.True(o.StockReservedTimeoutSeconds > o.PendingTimeoutSeconds);
        Assert.True(o.IntervalSeconds < o.PendingTimeoutSeconds);
    }
}
