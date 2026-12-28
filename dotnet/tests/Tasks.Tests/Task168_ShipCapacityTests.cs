using Tasks.Task168_ShipCapacity;

namespace Tasks.Tests;

public class Task168_ShipCapacityTests
{
    [Theory]
    [InlineData(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, 5, 15)]
    [InlineData(new[] { 3, 2, 2, 4, 1, 4 }, 3, 6)]
    [InlineData(new[] { 5, 1 }, 10, 5)]
    [InlineData(new int[0], 1, 0)]
    public void Minimal(int[] weights, int days, long expected) =>
        Assert.Equal(expected, ShipCapacity.Minimal(weights, days));

    [Fact]
    public void Большие_веса() =>
        Assert.Equal(2L * int.MaxValue, ShipCapacity.Minimal([int.MaxValue, int.MaxValue], 1));

    [Fact]
    public void Неверные_дни() => Assert.Throws<ArgumentOutOfRangeException>(() => ShipCapacity.Minimal([1], 0));
}
