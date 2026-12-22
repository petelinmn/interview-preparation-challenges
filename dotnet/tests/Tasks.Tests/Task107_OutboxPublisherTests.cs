using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task107_Outbox;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task107_OutboxPublisherTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeRepository(params OutboxMessage[] pending) : IOutboxRepository
    {
        public int? RequestedLimit;
        public CancellationToken GetToken;
        public List<(long[] Ids, CancellationToken Token)> Marked { get; } = [];
        public Exception? MarkError { get; set; }

        public Task<IReadOnlyList<OutboxMessage>> GetPending(int limit, CancellationToken cancellationToken)
        {
            RequestedLimit = limit;
            GetToken = cancellationToken;
            return Task.FromResult<IReadOnlyList<OutboxMessage>>(pending);
        }

        public Task MarkPublished(IReadOnlyCollection<long> ids, CancellationToken cancellationToken)
        {
            lock (Marked) Marked.Add((ids.ToArray(), cancellationToken));
            return MarkError is null ? Task.CompletedTask : Task.FromException(MarkError);
        }
    }

    private sealed class FakeBus(Func<OutboxMessage, CancellationToken, Task>? handler = null) : IMessageBus
    {
        private readonly ConcurrentDictionary<string, int> _insidePerAggregate = new();
        private int _inside;
        private int _maxInside;

        public ConcurrentQueue<long> Started { get; } = new();
        public ConcurrentQueue<long> Done { get; } = new();
        public bool AggregateOverlap { get; private set; }
        public int MaxInside => Volatile.Read(ref _maxInside);
        public int StartedCount => Started.Count;

        public async Task Publish(OutboxMessage message, CancellationToken cancellationToken)
        {
            Started.Enqueue(message.Id);
            if (_insidePerAggregate.AddOrUpdate(message.AggregateId, 1, (_, c) => c + 1) > 1)
                AggregateOverlap = true;
            var now = Interlocked.Increment(ref _inside);
            int seen;
            while (now > (seen = Volatile.Read(ref _maxInside)) && Interlocked.CompareExchange(ref _maxInside, now, seen) != seen) { }

            try
            {
                if (handler is not null) await handler(message, cancellationToken);
                else await Task.Yield();
                Done.Enqueue(message.Id);
            }
            finally
            {
                Interlocked.Decrement(ref _inside);
                _insidePerAggregate.AddOrUpdate(message.AggregateId, 0, (_, c) => c - 1);
            }
        }
    }

    private static OutboxMessage M(long id, string aggregate) => new(id, aggregate, $"payload {id}");

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var repo = new FakeRepository();
        var bus = new FakeBus();
        Assert.Throws<ArgumentNullException>(() => new OutboxPublisher(null!, bus));
        Assert.Throws<ArgumentNullException>(() => new OutboxPublisher(repo, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OutboxPublisher(repo, bus, batchSize: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new OutboxPublisher(repo, bus, maxDegreeOfParallelism: 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyBatch_NoMark()
    {
        var repo = new FakeRepository();

        var report = await new OutboxPublisher(repo, new FakeBus(), batchSize: 50).PublishPendingAsync();

        Assert.Equal(new PublishReport(0, 0, 0), report);
        Assert.Equal(50, repo.RequestedLimit);
        Assert.Empty(repo.Marked);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PublishesAll_MarksOnceSorted()
    {
        var repo = new FakeRepository(M(3, "b"), M(1, "a"), M(2, "a"), M(4, "c"));
        var bus = new FakeBus();

        var report = await new OutboxPublisher(repo, bus).PublishPendingAsync();

        Assert.Equal(new PublishReport(4, 0, 0), report);
        Assert.Single(repo.Marked);
        Assert.Equal([1L, 2L, 3L, 4L], repo.Marked[0].Ids);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SameAggregate_SequentialAndOrderedById()
    {
        var repo = new FakeRepository(M(5, "a"), M(2, "a"), M(9, "a"), M(1, "a"), M(7, "b"), M(3, "b"));
        var bus = new FakeBus((_, _) => Task.Delay(5));

        await new OutboxPublisher(repo, bus, maxDegreeOfParallelism: 8).PublishPendingAsync();

        Assert.False(bus.AggregateOverlap, "messages of one aggregate must not be published concurrently");
        var started = bus.Started.ToList();
        Assert.Equal([1L, 2L, 5L, 9L], started.Where(id => id is 1 or 2 or 5 or 9));
        Assert.Equal([3L, 7L], started.Where(id => id is 3 or 7));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentAggregates_RunInParallel()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var repo = new FakeRepository(M(1, "a"), M(2, "b"), M(3, "c"));
        var bus = new FakeBus((_, _) => gate.Task);

        var run = new OutboxPublisher(repo, bus, maxDegreeOfParallelism: 4).PublishPendingAsync();

        await TestWait.Until(() => bus.StartedCount == 3, "aggregates should be published in parallel");
        gate.SetResult();

        Assert.Equal(new PublishReport(3, 0, 0), await run.WaitAsync(TestWait.Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MaxDegreeOfParallelism_IsRespected()
    {
        var repo = new FakeRepository(Enumerable.Range(1, 8).Select(i => M(i, $"agg{i}")).ToArray());
        var bus = new FakeBus((_, _) => Task.Delay(20));

        await new OutboxPublisher(repo, bus, maxDegreeOfParallelism: 2).PublishPendingAsync();

        Assert.InRange(bus.MaxInside, 1, 2);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Failure_SkipsRestOfAggregate_OthersContinue()
    {
        var repo = new FakeRepository(M(1, "a"), M(2, "a"), M(3, "a"), M(4, "a"), M(5, "b"), M(6, "b"));
        var bus = new FakeBus((m, _) => m.Id switch
        {
            2 => Task.FromException(new HttpRequestException()),
            6 => throw new InvalidOperationException(),
            _ => Task.CompletedTask,
        });

        var report = await new OutboxPublisher(repo, bus).PublishPendingAsync();

        Assert.Equal(new PublishReport(2, 2, 2), report);
        Assert.DoesNotContain(3L, bus.Started);
        Assert.DoesNotContain(4L, bus.Started);
        Assert.Equal([1L, 5L], repo.Marked.Single().Ids);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllFailed_NoMark()
    {
        var repo = new FakeRepository(M(1, "a"), M(2, "b"));
        var bus = new FakeBus((_, _) => Task.FromException(new TimeoutException()));

        var report = await new OutboxPublisher(repo, bus).PublishPendingAsync();

        Assert.Equal(new PublishReport(0, 2, 0), report);
        Assert.Empty(repo.Marked);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_MarksWhatWasPublished_ThenThrows()
    {
        using var cts = new CancellationTokenSource();
        var repo = new FakeRepository(M(1, "a"), M(2, "b"), M(3, "b"));
        var bus = new FakeBus((m, ct) => m.Id == 2 ? Task.Delay(Timeout.Infinite, ct) : Task.CompletedTask);

        var run = new OutboxPublisher(repo, bus).PublishPendingAsync(cts.Token);
        await TestWait.Until(() => bus.Done.Contains(1) && bus.Started.Contains(2));
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(TestWait.Short));
        var mark = Assert.Single(repo.Marked);
        Assert.Equal([1L], mark.Ids);
        Assert.False(mark.Token.CanBeCanceled, "marking after cancellation must not use the canceled token");
        Assert.DoesNotContain(3L, bus.Started);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TokenReachesRepositoryAndBus()
    {
        using var cts = new CancellationTokenSource();
        var repo = new FakeRepository(M(1, "a"));
        CancellationToken busToken = default;
        var bus = new FakeBus((_, ct) => { busToken = ct; return Task.CompletedTask; });

        await new OutboxPublisher(repo, bus).PublishPendingAsync(cts.Token);

        Assert.Equal(cts.Token, repo.GetToken);
        Assert.True(busToken.CanBeCanceled, "the caller's token (or one linked to it) should reach the bus");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MarkFailure_Propagates()
    {
        var repo = new FakeRepository(M(1, "a")) { MarkError = new TimeoutException() };

        await Assert.ThrowsAsync<TimeoutException>(() => new OutboxPublisher(repo, new FakeBus()).PublishPendingAsync());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_NothingCalled()
    {
        var repo = new FakeRepository(M(1, "a"));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new OutboxPublisher(repo, new FakeBus()).PublishPendingAsync(new CancellationToken(canceled: true)));

        Assert.Null(repo.RequestedLimit);
    }
}
