using Tasks.Task8_IntervalSet;

namespace Tasks.Tests;

public class Task8_IntervalSetTests
{
    private static Interval I(int start, int end) => new(start, end);

    private static IntervalSet Create(params (int Start, int End)[] intervals)
    {
        var set = new IntervalSet();
        foreach (var (start, end) in intervals)
            set.Add(start, end);
        return set;
    }

    // ------------------------------------------------------------- аргументы

    [Fact]
    public void StartGreaterThanEnd_Throws()
    {
        var set = Create((0, 10));

        Assert.ThrowsAny<ArgumentException>(() => set.Add(5, 4));
        Assert.ThrowsAny<ArgumentException>(() => set.Remove(5, 4));
        Assert.Equal([I(0, 10)], set.GetIntervals());
    }

    [Fact]
    public void EmptyInterval_IsIgnored()
    {
        var set = Create((0, 10));

        set.Add(20, 20);
        set.Remove(5, 5);

        Assert.Equal([I(0, 10)], set.GetIntervals());
        Assert.Equal(10, set.TotalLength);
    }

    // --------------------------------------------------------------- базовое

    [Fact]
    public void NewSet_IsEmpty()
    {
        var set = new IntervalSet();

        Assert.Empty(set.GetIntervals());
        Assert.Equal(0, set.TotalLength);
        Assert.False(set.Contains(0));
    }

    [Fact]
    public void Contains_RespectsHalfOpenBounds()
    {
        var set = Create((10, 20));

        Assert.False(set.Contains(9));
        Assert.True(set.Contains(10));   // start входит
        Assert.True(set.Contains(19));
        Assert.False(set.Contains(20));  // end не входит
    }

    [Fact]
    public void DisjointIntervals_AreKeptSorted()
    {
        var set = Create((50, 60), (10, 20), (30, 40));

        Assert.Equal([I(10, 20), I(30, 40), I(50, 60)], set.GetIntervals());
        Assert.Equal(30, set.TotalLength);
    }

    [Fact]
    public void GetIntervals_ReturnsSnapshot()
    {
        var set = Create((0, 10));
        var snapshot = set.GetIntervals();

        set.Add(20, 30);

        Assert.Equal([I(0, 10)], snapshot);
    }

    // ------------------------------------------------------------------- Add

    [Fact]
    public void Add_Overlapping_Merges()
    {
        var set = Create((1, 4), (2, 6));

        Assert.Equal([I(1, 6)], set.GetIntervals());
        Assert.Equal(5, set.TotalLength);
    }

    [Fact]
    public void Add_TouchingOnTheRight_Merges()
    {
        var set = Create((1, 3), (3, 5));

        Assert.Equal([I(1, 5)], set.GetIntervals());
    }

    [Fact]
    public void Add_TouchingOnTheLeft_Merges()
    {
        var set = Create((3, 5), (1, 3));

        Assert.Equal([I(1, 5)], set.GetIntervals());
    }

    [Fact]
    public void Add_WithGapOfOne_DoesNotMerge()
    {
        var set = Create((1, 3), (4, 6));

        Assert.Equal([I(1, 3), I(4, 6)], set.GetIntervals());
        Assert.False(set.Contains(3));
    }

    [Fact]
    public void Add_InsideExisting_ChangesNothing()
    {
        var set = Create((0, 100));

        set.Add(10, 20);

        Assert.Equal([I(0, 100)], set.GetIntervals());
        Assert.Equal(100, set.TotalLength);
    }

    [Fact]
    public void Add_CoveringSeveral_AbsorbsAllOfThem()
    {
        var set = Create((10, 20), (30, 40), (50, 60), (70, 80));

        set.Add(15, 55);

        Assert.Equal([I(10, 60), I(70, 80)], set.GetIntervals());
        Assert.Equal(60, set.TotalLength);
    }

    [Fact]
    public void Add_BridgingGap_JoinsNeighbours()
    {
        var set = Create((0, 10), (20, 30));

        set.Add(10, 20); // касается обоих

        Assert.Equal([I(0, 30)], set.GetIntervals());
    }

    [Fact]
    public void Add_Same_IsIdempotent()
    {
        var set = Create((5, 10), (5, 10), (5, 10));

        Assert.Equal([I(5, 10)], set.GetIntervals());
        Assert.Equal(5, set.TotalLength);
    }

    [Fact]
    public void NegativeCoordinates_AreSupported()
    {
        var set = Create((-10, -5), (-5, 0));

        Assert.Equal([I(-10, 0)], set.GetIntervals());
        Assert.True(set.Contains(-10));
        Assert.False(set.Contains(0));
    }

    [Fact]
    public void TotalLength_DoesNotOverflowInt()
    {
        var set = Create((int.MinValue, int.MaxValue));

        Assert.Equal((long)int.MaxValue - int.MinValue, set.TotalLength);
        Assert.True(set.Contains(int.MinValue));
        Assert.True(set.Contains(0));
        Assert.False(set.Contains(int.MaxValue));
    }

    // ---------------------------------------------------------------- Remove

    [Fact]
    public void Remove_Middle_SplitsInterval()
    {
        var set = Create((0, 10));

        set.Remove(3, 5);

        Assert.Equal([I(0, 3), I(5, 10)], set.GetIntervals());
        Assert.Equal(8, set.TotalLength);
        Assert.True(set.Contains(2));
        Assert.False(set.Contains(3));
        Assert.False(set.Contains(4));
        Assert.True(set.Contains(5));
    }

    [Fact]
    public void Remove_LeftPart()
    {
        var set = Create((0, 10));

        set.Remove(-5, 4);

        Assert.Equal([I(4, 10)], set.GetIntervals());
    }

    [Fact]
    public void Remove_RightPart()
    {
        var set = Create((0, 10));

        set.Remove(6, 100);

        Assert.Equal([I(0, 6)], set.GetIntervals());
    }

    [Fact]
    public void Remove_Exact_RemovesInterval()
    {
        var set = Create((0, 10), (20, 30));

        set.Remove(0, 10);

        Assert.Equal([I(20, 30)], set.GetIntervals());
        Assert.Equal(10, set.TotalLength);
    }

    [Fact]
    public void Remove_InGap_ChangesNothing()
    {
        var set = Create((0, 10), (20, 30));

        set.Remove(12, 18);

        Assert.Equal([I(0, 10), I(20, 30)], set.GetIntervals());
    }

    [Fact]
    public void Remove_TouchingOnly_ChangesNothing()
    {
        var set = Create((0, 10), (20, 30));

        set.Remove(10, 20); // ровно по "дырке", края касаются интервалов

        Assert.Equal([I(0, 10), I(20, 30)], set.GetIntervals());
        Assert.Equal(20, set.TotalLength);
    }

    [Fact]
    public void Remove_AcrossSeveral_TrimsEdgesAndDropsMiddle()
    {
        var set = Create((0, 10), (20, 30), (40, 50), (60, 70));

        set.Remove(5, 45);

        Assert.Equal([I(0, 5), I(45, 50), I(60, 70)], set.GetIntervals());
        Assert.Equal(20, set.TotalLength);
    }

    [Fact]
    public void Remove_Everything()
    {
        var set = Create((0, 10), (20, 30));

        set.Remove(int.MinValue, int.MaxValue);

        Assert.Empty(set.GetIntervals());
        Assert.Equal(0, set.TotalLength);
    }

    [Fact]
    public void Remove_FromEmpty_DoesNothing()
    {
        var set = new IntervalSet();

        set.Remove(0, 10);

        Assert.Empty(set.GetIntervals());
    }

    [Fact]
    public void AddAfterRemove_MergesBack()
    {
        var set = Create((0, 10));
        set.Remove(3, 5);

        set.Add(3, 5);

        Assert.Equal([I(0, 10)], set.GetIntervals());
    }

    // ------------------------------------------- сверка с эталонной моделью

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void RandomOperations_MatchBitmapModel(int seed)
    {
        // Модель: массив флагов "занята ли точка". Интервалы из него восстанавливаются однозначно.
        const int size = 200;
        var model = new bool[size];
        var set = new IntervalSet();
        var rnd = new Random(seed);

        for (var step = 0; step < 3_000; step++)
        {
            var a = rnd.Next(size + 1);
            var b = rnd.Next(size + 1);
            var (start, end) = (Math.Min(a, b), Math.Max(a, b));
            if (rnd.Next(3) == 0)
                end = Math.Min(size, start + rnd.Next(5)); // короткие интервалы — больше касаний

            var add = rnd.Next(2) == 0;
            if (add)
                set.Add(start, end);
            else
                set.Remove(start, end);
            for (var p = start; p < end; p++)
                model[p] = add;

            Assert.Equal(FromBitmap(model), set.GetIntervals());
            Assert.Equal(model.Count(x => x), set.TotalLength);

            var probe = rnd.Next(-1, size + 1);
            Assert.Equal(probe is >= 0 and < size && model[probe], set.Contains(probe));
        }
    }

    // ------------------------------------------------------- производительность

    [Fact(Timeout = 5_000)]
    public async Task ManyIntervals_ContainsIsLogarithmic()
    {
        // 20 000 непересекающихся интервалов и 2 000 000 запросов Contains.
        // Линейный перебор — это ~2 * 10^10 сравнений, в таймаут не уложится.
        const int count = 20_000;
        var set = new IntervalSet();

        await Task.Run(() =>
        {
            var rnd = new Random(1);
            foreach (var i in Enumerable.Range(0, count).OrderBy(_ => rnd.Next()))
                set.Add(i * 10, i * 10 + 5);

            for (var q = 0; q < 2_000_000; q++)
            {
                var point = rnd.Next(count * 10);
                Assert.Equal(point % 10 < 5, set.Contains(point));
            }
        });

        Assert.Equal(count, set.GetIntervals().Count);
        Assert.Equal(count * 5L, set.TotalLength);
    }

    // ---------------------------------------------------------------- helpers

    private static List<Interval> FromBitmap(bool[] bits)
    {
        var result = new List<Interval>();
        var i = 0;
        while (i < bits.Length)
        {
            if (!bits[i])
            {
                i++;
                continue;
            }

            var start = i;
            while (i < bits.Length && bits[i])
                i++;
            result.Add(new Interval(start, i));
        }
        return result;
    }
}
