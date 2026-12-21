using Tasks.Task93_IteratorValidation;

namespace Tasks.Tests;

public class Task93_SafeIteratorsTests
{
    private static IEnumerable<int> Counting(Action onPull)
    {
        var i = 0;
        while (true)
        {
            onPull();
            yield return i++;
        }
    }

    [Fact]
    public void Take_ValidatesImmediately()
    {
        Assert.Throws<ArgumentNullException>(() => SafeIterators.Take<int>(null!, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SafeIterators.Take([1], -1));
    }

    [Fact]
    public void Chunk_ValidatesImmediately()
    {
        Assert.Throws<ArgumentNullException>(() => SafeIterators.Chunk<int>(null!, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => SafeIterators.Chunk([1], 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => SafeIterators.Chunk([1], -2));
    }

    [Fact]
    public void Countdown_ValidatesImmediately() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => SafeIterators.Countdown(-1));

    [Fact]
    public void Take_IsLazy_UntilEnumerated()
    {
        var pulls = 0;

        var result = SafeIterators.Take(Counting(() => pulls++), 3);

        Assert.Equal(0, pulls);
        Assert.Equal([0, 1, 2], result.ToList());
    }

    [Fact]
    public void Take_DoesNotReadBeyondCount_FromInfiniteSource()
    {
        var pulls = 0;

        var items = SafeIterators.Take(Counting(() => pulls++), 3).ToList();

        Assert.Equal(3, items.Count);
        Assert.Equal(3, pulls);
    }

    [Fact]
    public void Take_ZeroCount_NeverTouchesSource()
    {
        var pulls = 0;

        Assert.Empty(SafeIterators.Take(Counting(() => pulls++), 0));
        Assert.Equal(0, pulls);
    }

    [Fact]
    public void Take_MoreThanAvailable_ReturnsAll() =>
        Assert.Equal([1, 2], SafeIterators.Take([1, 2], 10));

    [Fact]
    public void Take_CanBeEnumeratedTwice()
    {
        var result = SafeIterators.Take([1, 2, 3], 2);

        Assert.Equal([1, 2], result);
        Assert.Equal([1, 2], result);
    }

    [Fact]
    public void Chunk_SplitsIntoParts_LastMayBeShorter()
    {
        var chunks = SafeIterators.Chunk([1, 2, 3, 4, 5], 2).ToList();

        Assert.Equal(3, chunks.Count);
        Assert.Equal([1, 2], chunks[0]);
        Assert.Equal([3, 4], chunks[1]);
        Assert.Equal([5], chunks[2]);
    }

    [Fact]
    public void Chunk_EveryPartIsSeparateArray()
    {
        var chunks = SafeIterators.Chunk([1, 2, 3, 4], 2).ToList();

        Assert.NotSame(chunks[0], chunks[1]);
        Assert.Equal([1, 2], chunks[0]);
    }

    [Fact]
    public void Chunk_Empty_ReturnsNothing() => Assert.Empty(SafeIterators.Chunk(Array.Empty<int>(), 3));

    [Fact]
    public void Chunk_IsLazy_ReadsOnlyWhatIsNeeded()
    {
        var pulls = 0;

        var first = SafeIterators.Chunk(Counting(() => pulls++), 3).First();

        Assert.Equal([0, 1, 2], first);
        Assert.Equal(3, pulls);
    }

    [Fact]
    public void Countdown_YieldsDownToZero()
    {
        Assert.Equal([3, 2, 1, 0], SafeIterators.Countdown(3));
        Assert.Equal([0], SafeIterators.Countdown(0));
    }
}
