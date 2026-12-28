using Tasks.Task169_CoinChange;

namespace Tasks.Tests;

public class Task169_CoinChangeTests
{
    [Theory]
    [InlineData(new[] { 1, 3, 4 }, 6, 2)]
    [InlineData(new[] { 2 }, 3, -1)]
    [InlineData(new[] { 5 }, 0, 0)]
    public void MinCoins(int[] coins, int amount, int expected) =>
        Assert.Equal(expected, CoinChange.MinCoins(coins, amount));

    [Theory]
    [InlineData(new[] { 1, 2, 5 }, 5, 4)]
    [InlineData(new[] { 2 }, 3, 0)]
    [InlineData(new[] { 7 }, 0, 1)]
    public void Ways(int[] coins, int amount, long expected) =>
        Assert.Equal(expected, CoinChange.Ways(coins, amount));
}
