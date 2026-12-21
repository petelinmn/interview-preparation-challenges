using Tasks.Task55_MinHeap;

namespace Tasks.Tests;

public class Task55_MinHeapTests
{
    [Fact]
    public void EmptyHeap_Throws()
    {
        var heap = new MinHeap<int>();

        Assert.Equal(0, heap.Count);
        Assert.Throws<InvalidOperationException>(() => heap.Peek());
        Assert.Throws<InvalidOperationException>(() => heap.Pop());
    }

    [Fact]
    public void Pop_ReturnsInAscendingOrder()
    {
        var heap = new MinHeap<int>();
        foreach (var x in new[] { 5, 3, 8, 1, 9, 2, 7 }) heap.Push(x);

        var result = new List<int>();
        while (heap.Count > 0) result.Add(heap.Pop());

        Assert.Equal([1, 2, 3, 5, 7, 8, 9], result);
    }

    [Fact]
    public void Peek_DoesNotRemove_AndTracksMinimum()
    {
        var heap = new MinHeap<int>();
        heap.Push(5);
        Assert.Equal(5, heap.Peek());
        heap.Push(2);
        Assert.Equal(2, heap.Peek());
        heap.Push(9);

        Assert.Equal(2, heap.Peek());
        Assert.Equal(3, heap.Count);
    }

    [Fact]
    public void Duplicates_AreKept()
    {
        var heap = new MinHeap<int>();
        foreach (var x in new[] { 2, 1, 2, 1, 2 }) heap.Push(x);

        Assert.Equal([1, 1, 2, 2, 2], Drain(heap));
    }

    [Fact]
    public void CustomComparer_MakesMaxHeap()
    {
        var heap = new MinHeap<int>(Comparer<int>.Create((a, b) => b.CompareTo(a)));
        foreach (var x in new[] { 3, 10, 1, 7 }) heap.Push(x);

        Assert.Equal([10, 7, 3, 1], Drain(heap));
    }

    [Fact]
    public void WorksWithReferenceTypesAndCustomOrder()
    {
        var heap = new MinHeap<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var s in new[] { "pear", "Apple", "fig", "banana" }) heap.Push(s);

        Assert.Equal(["Apple", "banana", "fig", "pear"], Drain(heap));
    }

    [Fact]
    public void RandomOperations_MatchSortedOrder()
    {
        var random = new Random(11);
        var heap = new MinHeap<int>();
        var reference = new List<int>();

        for (var i = 0; i < 20_000; i++)
        {
            if (reference.Count == 0 || random.Next(3) > 0)
            {
                var value = random.Next(1000);
                heap.Push(value);
                reference.Add(value);
            }
            else
            {
                var min = reference.Min();
                reference.Remove(min);
                Assert.Equal(min, heap.Pop());
            }

            Assert.Equal(reference.Count, heap.Count);
        }
    }

    [Fact(Timeout = 10_000)]
    public async Task LogarithmicOperations_HandleLargeInput() => await Task.Run(() =>
    {
        // Вставка в отсортированный список или линейный поиск минимума здесь не уложатся.
        var random = new Random(5);
        var heap = new MinHeap<int>();
        for (var i = 0; i < 300_000; i++) heap.Push(random.Next());

        var previous = int.MinValue;
        while (heap.Count > 0)
        {
            var current = heap.Pop();
            Assert.True(current >= previous);
            previous = current;
        }
    });

    private static List<T> Drain<T>(MinHeap<T> heap)
    {
        var result = new List<T>();
        while (heap.Count > 0) result.Add(heap.Pop());
        return result;
    }
}
