using Tasks.Task44_DateTime;

namespace Tasks.Tests;

public class Task44_DateHelpersTests
{
    private static DateOnly D(int year, int month, int day) => new(year, month, day);

    [Theory]
    [InlineData(2000, 5, 20, 2026, 5, 19, 25)]
    [InlineData(2000, 5, 20, 2026, 5, 20, 26)]
    [InlineData(2000, 5, 20, 2026, 12, 31, 26)]
    [InlineData(2000, 12, 31, 2026, 1, 1, 25)]
    [InlineData(2026, 1, 1, 2026, 6, 1, 0)]
    [InlineData(2024, 2, 29, 2028, 2, 29, 4)]
    [InlineData(2024, 2, 29, 2028, 2, 28, 3)]
    public void AgeOn(int by, int bm, int bd, int ty, int tm, int td, int expected) =>
        Assert.Equal(expected, DateHelpers.AgeOn(D(by, bm, bd), D(ty, tm, td)));

    [Fact]
    public void AgeOn_BirthInFuture_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => DateHelpers.AgeOn(D(2030, 1, 1), D(2026, 1, 1)));

    [Fact]
    public void IsWeekend()
    {
        Assert.True(DateHelpers.IsWeekend(D(2026, 5, 16)));  // суббота
        Assert.True(DateHelpers.IsWeekend(D(2026, 5, 17)));  // воскресенье
        Assert.False(DateHelpers.IsWeekend(D(2026, 5, 15))); // пятница
        Assert.False(DateHelpers.IsWeekend(D(2026, 5, 18))); // понедельник
    }

    [Theory]
    [InlineData(2026, 5, 13, 2026, 5, 14)] // среда -> четверг
    [InlineData(2026, 5, 15, 2026, 5, 18)] // пятница -> понедельник
    [InlineData(2026, 5, 16, 2026, 5, 18)] // суббота -> понедельник
    [InlineData(2026, 5, 17, 2026, 5, 18)] // воскресенье -> понедельник
    [InlineData(2026, 12, 31, 2027, 1, 1)] // через границу года (пятница)
    public void NextBusinessDay(int y, int m, int d, int ey, int em, int ed) =>
        Assert.Equal(D(ey, em, ed), DateHelpers.NextBusinessDay(D(y, m, d)));

    [Theory]
    [InlineData(2026, 1, 31)]
    [InlineData(2026, 2, 28)]
    [InlineData(2024, 2, 29)]
    [InlineData(1900, 2, 28)]
    [InlineData(2000, 2, 29)]
    [InlineData(2026, 4, 30)]
    [InlineData(2026, 12, 31)]
    public void LastDayOfMonth(int year, int month, int day) =>
        Assert.Equal(D(year, month, day), DateHelpers.LastDayOfMonth(year, month));

    [Theory]
    [InlineData(0)]
    [InlineData(13)]
    public void LastDayOfMonth_InvalidMonth_Throws(int month) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => DateHelpers.LastDayOfMonth(2026, month));

    [Theory]
    [InlineData(0, 0, 0, "0s")]
    [InlineData(0, 0, 45, "45s")]
    [InlineData(0, 1, 0, "1m 00s")]
    [InlineData(0, 5, 3, "5m 03s")]
    [InlineData(0, 59, 59, "59m 59s")]
    [InlineData(1, 0, 0, "1h 00m")]
    [InlineData(1, 5, 59, "1h 05m")]
    [InlineData(26, 30, 0, "26h 30m")]
    public void FormatDuration(int hours, int minutes, int seconds, string expected) =>
        Assert.Equal(expected, DateHelpers.FormatDuration(new TimeSpan(hours, minutes, seconds)));

    [Fact]
    public void FormatDuration_DropsFractionsOfSecond() =>
        Assert.Equal("5s", DateHelpers.FormatDuration(TimeSpan.FromMilliseconds(5_900)));

    [Fact]
    public void FormatDuration_Negative_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => DateHelpers.FormatDuration(TimeSpan.FromSeconds(-1)));
}
