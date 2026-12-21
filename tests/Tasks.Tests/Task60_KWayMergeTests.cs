using Tasks.Task60_KWayMerge;

namespace Tasks.Tests;

public class Task60_KWayMergeTests
{
    [Fact]
    public void MergesSortedSources() =>
        Assert.Equal([1, 2, 3, 4, 5, 6, 7, 8, 9],
            KWayMerge.Merge<int>([[1, 4, 7], [2, 5, 8], [3, 6, 9]]));

    [Fact]
    public void DifferentLengths_AndEmptySources() =>
        Assert.Equal([1, 2, 3, 4, 10],
            KWayMerge.Merge<int>([[], [1, 10], [], [2, 3, 4], []]));

    [Fact]
    public void NoSources_OrOnlyEmptyOnes()
    {
        Assert.Empty(KWayMerge.Merge(Array.Empty<int[]>()));
        Assert.Empty(KWayMerge.Merge<int>([[], []]));
    }

    [Fact]
    public void SingleSource_PassesThrough() => Assert.Equal([1, 1, 2], KWayMerge.Merge<int>([[1, 1, 2]]));

    [Fact]
    public void CustomComparer_Descending()
    {
        var descending = Comparer<int>.Create((a, b) => b.CompareTo(a));

        Assert.Equal([9, 8, 5, 3, 1], KWayMerge.Merge<int>([[9, 5, 1], [8, 3]], descending));
    }

    [Fact]
    public void EqualElements_AreOrderedBySourceIndex()
    {
        var byKey = Comparer<(int Key, string Tag)>.Create((a, b) => a.Key.CompareTo(b.Key));
        (int, string)[][] sources =
        [
            [(1, "a0"), (2, "a1")],
            [(1, "b0"), (2, "b1")],
            [(1, "c0")],
        ];

        var merged = KWayMerge.Merge<(int Key, string Tag)>(sources.Select(s => s.AsEnumerable()), byKey);

        Assert.Equal(["a0", "b0", "c0", "a1", "b1"], merged.Select(x => x.Tag));
    }

    [Fact]
    public void IsLazy_ReadsOnlyWhatIsNeeded()
    {
        var pulled = 0;
        IEnumerable<int> Counting(IEnumerable<int> data)
        {
            foreach (var x in data)
            {
                pulled++;
                yield return x;
            }
        }

        var merged = KWayMerge.Merge([Counting([1, 3, 5, 7, 9]), Counting([2, 4, 6, 8, 10])]);
        Assert.Equal(0, pulled);

        var firstThree = merged.Take(3).ToList();

        Assert.Equal([1, 2, 3], firstThree);
        Assert.InRange(pulled, 3, 5);
    }

    [Fact]
    public void WorksWithInfiniteSources()
    {
        static IEnumerable<long> Multiples(long step)
        {
            for (long x = 0; ; x += step) yield return x;
        }

        var merged = KWayMerge.Merge([Multiples(2), Multiples(3), Multiples(5)]).Take(10).ToList();

        // кратные 2: 0 2 4 6 8..; кратные 3: 0 3 6 9..; кратные 5: 0 5 10..
        Assert.Equal([0L, 0, 0, 2, 3, 4, 5, 6, 6, 8], merged);
    }

    [Fact]
    public void DisposesAllSources_EvenWhenConsumerStopsEarly()
    {
        var disposed = 0;
        IEnumerable<int> Tracked(int[] data)
        {
            try
            {
                foreach (var x in data) yield return x;
            }
            finally
            {
                disposed++;
            }
        }

        var firstTwo = KWayMerge.Merge([Tracked([1, 2, 3]), Tracked([4, 5, 6]), Tracked([7])]).Take(2).ToList();

        Assert.Equal([1, 2], firstTwo);
        Assert.Equal(3, disposed);
    }

    [Fact]
    public void NullSources_ThrowsImmediately() =>
        Assert.Throws<ArgumentNullException>(() => { KWayMerge.Merge<int>(null!); });

    [Fact]
    public void RandomInput_MatchesFullSort()
    {
        var random = new Random(9);
        var sources = Enumerable.Range(0, 200)
            .Select(_ => Enumerable.Range(0, random.Next(0, 100)).Select(_ => random.Next(1000)).Order().ToArray())
            .ToList();

        var merged = KWayMerge.Merge(sources.Select(s => s.AsEnumerable())).ToList();

        Assert.Equal(sources.SelectMany(s => s).Order(), merged);
    }
}
