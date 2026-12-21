using Tasks.Task38_Iterators;

namespace Tasks.Tests;

public class Task38_SequencesTests
{
    [Fact]
    public void Fibonacci_IsInfinite_AndLazy()
    {
        Assert.Equal([0L, 1, 1, 2, 3, 5, 8, 13, 21, 34], Sequences.Fibonacci().Take(10));
        Assert.Equal(55L, Sequences.Fibonacci().Skip(10).First());
        Assert.Equal(7540113804746346429L, Sequences.Fibonacci().ElementAt(92));
    }

    [Fact]
    public void Fibonacci_CanBeEnumeratedTwice()
    {
        var sequence = Sequences.Fibonacci();

        Assert.Equal(sequence.Take(5), sequence.Take(5));
    }

    [Fact]
    public void EveryNth()
    {
        Assert.Equal([3, 6, 9], Sequences.EveryNth(Enumerable.Range(1, 10), 3));
        Assert.Equal([1, 2, 3], Sequences.EveryNth([1, 2, 3], 1));
        Assert.Empty(Sequences.EveryNth([1, 2], 5));
    }

    [Fact]
    public void EveryNth_WorksOnInfiniteSource() =>
        Assert.Equal([1L, 5, 21], Sequences.EveryNth(Sequences.Fibonacci(), 3).Take(3));

    [Fact]
    public void EveryNth_InvalidArguments_ThrowImmediately()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => { Sequences.EveryNth([1], 0); });
        Assert.Throws<ArgumentNullException>(() => { Sequences.EveryNth<int>(null!, 2); });
    }

    [Fact]
    public void MyWhere_FiltersInOrder() =>
        Assert.Equal([2, 4], Sequences.MyWhere([1, 2, 3, 4, 5], x => x % 2 == 0));

    [Fact]
    public void MyWhere_IsLazy()
    {
        var calls = 0;

        var query = Sequences.MyWhere([1, 2, 3], x => { calls++; return true; });
        Assert.Equal(0, calls);

        Assert.Equal(1, query.First());
        Assert.Equal(1, calls);
    }

    [Fact]
    public void MyWhere_WorksOnInfiniteSource() =>
        Assert.Equal([0L, 2, 8], Sequences.MyWhere(Sequences.Fibonacci(), x => x % 2 == 0).Take(3));

    [Fact]
    public void MyWhere_InvalidArguments_ThrowImmediately()
    {
        Assert.Throws<ArgumentNullException>(() => { Sequences.MyWhere<int>(null!, _ => true); });
        Assert.Throws<ArgumentNullException>(() => { Sequences.MyWhere([1], null!); });
    }
}
