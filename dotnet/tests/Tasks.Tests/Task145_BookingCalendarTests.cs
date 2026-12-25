using Tasks.Task145_BookingCalendar;

namespace Tasks.Tests;

public class Task145_BookingCalendarTests
{
    [Fact]
    public void NonOverlapping_AreAccepted_InOrder()
    {
        var c = new BookingCalendar();
        Assert.True(c.TryBook(60, 90));
        Assert.True(c.TryBook(0, 60));
        Assert.True(c.TryBook(90, 120));

        Assert.Equal([new Booking(0, 60), new Booking(60, 90), new Booking(90, 120)], c.Bookings);
    }

    [Theory]
    [InlineData(50, 70)]   // хвост перекрывает начало
    [InlineData(70, 100)]  // начало внутри
    [InlineData(60, 90)]   // совпадает
    [InlineData(40, 120)]  // накрывает целиком
    [InlineData(65, 70)]   // внутри
    public void Overlap_IsRejected_AndChangesNothing(int s, int e)
    {
        var c = new BookingCalendar();
        c.TryBook(60, 90);
        c.TryBook(200, 220);

        Assert.False(c.TryBook(s, e));
        Assert.Equal(2, c.Bookings.Count);
    }

    [Fact]
    public void Touching_IsNotOverlap()
    {
        var c = new BookingCalendar();
        c.TryBook(60, 90);
        Assert.True(c.TryBook(30, 60));
        Assert.True(c.TryBook(90, 91));
    }

    [Fact]
    public void InvalidInterval_Throws()
    {
        var c = new BookingCalendar();
        Assert.Throws<ArgumentException>(() => c.TryBook(5, 5));
        Assert.Throws<ArgumentException>(() => c.TryBook(9, 3));
    }

    [Fact]
    public void Cancel_RequiresExactMatch()
    {
        var c = new BookingCalendar();
        c.TryBook(60, 90);

        Assert.False(c.Cancel(60, 80));
        Assert.False(c.Cancel(0, 90));
        Assert.True(c.Cancel(60, 90));
        Assert.False(c.Cancel(60, 90));
        Assert.True(c.TryBook(70, 80));
    }

    [Fact]
    public void NextFree_SkipsBusy()
    {
        var c = new BookingCalendar();
        c.TryBook(10, 20);
        c.TryBook(25, 40);

        Assert.Equal(0, c.NextFree(0, 10));    // [0,10) помещается
        Assert.Equal(20, c.NextFree(12, 5));   // [20,25) помещается точно
        Assert.Equal(40, c.NextFree(5, 6));    // [5,11) и [20,26) задевают брони
        Assert.Equal(20, c.NextFree(15, 1));
        Assert.Equal(100, c.NextFree(100, 5));
    }

    [Fact]
    public void NextFree_InvalidDuration_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new BookingCalendar().NextFree(0, 0));

    [Fact]
    public void RandomOperations_MatchBruteForce()
    {
        var rnd = new Random(11);
        var c = new BookingCalendar();
        var model = new List<(int S, int E)>();
        for (var i = 0; i < 3000; i++)
        {
            var s = rnd.Next(0, 500);
            var e = s + rnd.Next(1, 30);
            if (rnd.Next(5) == 0 && model.Count > 0)
            {
                var m = model[rnd.Next(model.Count)];
                Assert.True(c.Cancel(m.S, m.E));
                model.Remove(m);
                continue;
            }

            var free = model.All(b => e <= b.S || b.E <= s);
            Assert.Equal(free, c.TryBook(s, e));
            if (free)
                model.Add((s, e));
        }

        Assert.Equal(model.OrderBy(b => b.S).Select(b => new Booking(b.S, b.E)), c.Bookings);
    }
}
