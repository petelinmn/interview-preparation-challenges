using Tasks.Task53_StackQueue;

namespace Tasks.Tests;

public class Task53_StackQueueTests
{
    [Fact]
    public void NewQueue_IsEmpty()
    {
        var queue = new StackQueue<int>();

        Assert.Equal(0, queue.Count);
        Assert.Throws<InvalidOperationException>(() => queue.Dequeue());
        Assert.Throws<InvalidOperationException>(() => queue.Peek());
    }

    [Fact]
    public void FifoOrder()
    {
        var queue = new StackQueue<int>();
        queue.Enqueue(1);
        queue.Enqueue(2);
        queue.Enqueue(3);

        Assert.Equal(3, queue.Count);
        Assert.Equal(1, queue.Dequeue());
        Assert.Equal(2, queue.Dequeue());
        Assert.Equal(3, queue.Dequeue());
        Assert.Equal(0, queue.Count);
    }

    [Fact]
    public void Peek_DoesNotRemove()
    {
        var queue = new StackQueue<string>();
        queue.Enqueue("a");
        queue.Enqueue("b");

        Assert.Equal("a", queue.Peek());
        Assert.Equal("a", queue.Peek());
        Assert.Equal(2, queue.Count);
    }

    [Fact]
    public void InterleavedEnqueueDequeue_KeepsOrder()
    {
        var queue = new StackQueue<int>();
        queue.Enqueue(1);
        queue.Enqueue(2);
        Assert.Equal(1, queue.Dequeue());

        queue.Enqueue(3);
        Assert.Equal(2, queue.Peek());
        queue.Enqueue(4);

        Assert.Equal(2, queue.Dequeue());
        Assert.Equal(3, queue.Dequeue());
        Assert.Equal(4, queue.Dequeue());
        Assert.Throws<InvalidOperationException>(() => queue.Dequeue());
    }

    [Fact]
    public void MatchesBuiltInQueue_OnRandomOperations()
    {
        var random = new Random(3);
        var mine = new StackQueue<int>();
        var reference = new Queue<int>();

        for (var i = 0; i < 20_000; i++)
        {
            if (reference.Count == 0 || random.Next(3) > 0)
            {
                mine.Enqueue(i);
                reference.Enqueue(i);
            }
            else if (random.Next(2) == 0)
            {
                Assert.Equal(reference.Dequeue(), mine.Dequeue());
            }
            else
            {
                Assert.Equal(reference.Peek(), mine.Peek());
            }

            Assert.Equal(reference.Count, mine.Count);
        }
    }

    [Fact(Timeout = 10_000)]
    public async Task OperationsAreAmortizedConstant() => await Task.Run(() =>
    {
        // Если Dequeue перекладывает всё туда-обратно, тут будет ~10^10 операций.
        const int n = 100_000;
        var queue = new StackQueue<int>();
        for (var i = 0; i < n; i++) queue.Enqueue(i);

        for (var i = 0; i < n; i++)
        {
            Assert.Equal(i, queue.Peek());
            Assert.Equal(i, queue.Dequeue());
            queue.Enqueue(n + i);
        }

        Assert.Equal(n, queue.Count);
    });
}
