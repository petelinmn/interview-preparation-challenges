using Tasks.Task146_OrderedLru;

namespace Tasks.Tests;

public class Task146_OrderedLruTests
{
    [Fact]
    public void Constructor_Validates()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderedLru<int, int>(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderedLru<int, int>(-1));
    }

    [Fact]
    public void Put_EvictsOldest()
    {
        var c = new OrderedLru<string, int>(2);
        c.Put("a", 1);
        c.Put("b", 2);
        c.Put("c", 3);

        Assert.Equal(2, c.Count);
        Assert.False(c.Peek("a", out _));
        Assert.Equal(["b", "c"], c.KeysOldestFirst);
    }

    [Fact]
    public void TryGet_RefreshesKey()
    {
        var c = new OrderedLru<string, int>(2);
        c.Put("a", 1);
        c.Put("b", 2);

        Assert.True(c.TryGet("a", out var v));
        Assert.Equal(1, v);
        c.Put("c", 3);

        Assert.True(c.Peek("a", out _));
        Assert.False(c.Peek("b", out _));
        Assert.Equal(["a", "c"], c.KeysOldestFirst);
    }

    [Fact]
    public void Peek_DoesNotRefresh()
    {
        var c = new OrderedLru<string, int>(2);
        c.Put("a", 1);
        c.Put("b", 2);

        Assert.True(c.Peek("a", out var v));
        Assert.Equal(1, v);
        c.Put("c", 3);

        Assert.False(c.Peek("a", out _));
        Assert.Equal(["b", "c"], c.KeysOldestFirst);
    }

    [Fact]
    public void Put_ExistingKey_ReplacesValue_AndRefreshes_WithoutEviction()
    {
        var c = new OrderedLru<string, int>(2);
        c.Put("a", 1);
        c.Put("b", 2);
        c.Put("a", 10);

        Assert.Equal(2, c.Count);
        Assert.Equal(["b", "a"], c.KeysOldestFirst);
        Assert.True(c.Peek("a", out var v));
        Assert.Equal(10, v);
    }

    [Fact]
    public void Miss_ReturnsFalse_AndDefault()
    {
        var c = new OrderedLru<string, int>(1);
        Assert.False(c.TryGet("x", out var v));
        Assert.Equal(0, v);
        Assert.False(c.Peek("x", out _));
    }

    [Fact]
    public void CapacityOne_KeepsOnlyLast()
    {
        var c = new OrderedLru<int, int>(1);
        for (var i = 0; i < 10; i++)
            c.Put(i, i);
        Assert.Equal([9], c.KeysOldestFirst);
    }
}
