using Tasks.Task149_OrderBook;

namespace Tasks.Tests;

public class Task149_OrderBookTests
{
    [Fact]
    public void Empty_HasNoBest()
    {
        var b = new OrderBook();
        Assert.Null(b.BestBid);
        Assert.Null(b.BestAsk);
        Assert.Empty(b.MarketBuy(5));
        Assert.Empty(b.MarketSell(5));
    }

    [Fact]
    public void Best_IsHighestBid_AndLowestAsk()
    {
        var b = new OrderBook();
        b.AddBid(99, 1);
        b.AddBid(101, 1);
        b.AddBid(100, 1);
        b.AddAsk(105, 1);
        b.AddAsk(103, 1);
        b.AddAsk(104, 1);

        Assert.Equal(101m, b.BestBid);
        Assert.Equal(103m, b.BestAsk);
    }

    [Fact]
    public void MarketBuy_WalksUpTheAsks()
    {
        var b = new OrderBook();
        b.AddAsk(104, 5);
        b.AddAsk(103, 2);
        b.AddAsk(103, 3);

        var fills = b.MarketBuy(7);

        Assert.Equal([new Fill(103m, 2), new Fill(103m, 3), new Fill(104m, 2)], fills);
        Assert.Equal(104m, b.BestAsk);
        Assert.Equal([(104m, 3)], b.Depth(false, 5));
    }

    [Fact]
    public void MarketSell_WalksDownTheBids_FifoWithinLevel()
    {
        var b = new OrderBook();
        b.AddBid(100, 4);
        b.AddBid(100, 6);
        b.AddBid(99, 10);

        var fills = b.MarketSell(5);

        Assert.Equal([new Fill(100m, 4), new Fill(100m, 1)], fills);
        Assert.Equal([(100m, 5), (99m, 10)], b.Depth(true, 5));
    }

    [Fact]
    public void NotEnoughLiquidity_FillsWhatExists()
    {
        var b = new OrderBook();
        b.AddAsk(10, 3);

        Assert.Equal([new Fill(10m, 3)], b.MarketBuy(100));
        Assert.Null(b.BestAsk);
        Assert.Empty(b.Depth(false, 5));
    }

    [Fact]
    public void Depth_AggregatesAndLimits()
    {
        var b = new OrderBook();
        b.AddAsk(10, 1);
        b.AddAsk(10, 2);
        b.AddAsk(11, 5);
        b.AddAsk(12, 7);

        Assert.Equal([(10m, 3), (11m, 5)], b.Depth(false, 2));
        Assert.Empty(b.Depth(false, 0));
        Assert.Equal(3, b.Depth(false, 99).Count);
    }

    [Fact]
    public void Validation()
    {
        var b = new OrderBook();
        Assert.Throws<ArgumentOutOfRangeException>(() => b.AddBid(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.AddAsk(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.MarketBuy(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.MarketSell(-1));
    }

    [Fact]
    public void PartialFill_KeepsRemainderAtHeadOfQueue()
    {
        var b = new OrderBook();
        b.AddAsk(10, 5);
        b.AddAsk(10, 5);

        Assert.Equal([new Fill(10m, 3)], b.MarketBuy(3));
        Assert.Equal([new Fill(10m, 2), new Fill(10m, 5)], b.MarketBuy(7));
        Assert.Null(b.BestAsk);
    }
}
