using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task95_UserEnricher;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task95_UserEnricherTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    // ---------- фейки ----------

    private sealed class FakeCache(Func<long, Task<string?>> handler) : ICacheRepository
    {
        public ConcurrentDictionary<long, int> Calls { get; } = new();
        public int TotalCalls => Calls.Values.Sum();

        public Task<string?> GetFullName(long userId)
        {
            Calls.AddOrUpdate(userId, 1, (_, c) => c + 1);
            return handler(userId);
        }
    }

    private sealed class FakeDb(Func<long, Task<string?>> handler) : IDbRepository
    {
        public ConcurrentDictionary<long, int> Calls { get; } = new();
        public int TotalCalls => Calls.Values.Sum();

        public Task<string?> GetFullName(long userId)
        {
            Calls.AddOrUpdate(userId, 1, (_, c) => c + 1);
            return handler(userId);
        }
    }

    private sealed class FakeSender : IEventSender
    {
        private readonly object _gate = new();
        private readonly List<(long UserId, string? FullName)> _sent = [];
        private int _inside;

        public Action<UserEvent>? OnSend { get; init; }
        public int MaxConcurrent { get; private set; }

        public IReadOnlyList<(long UserId, string? FullName)> Sent
        {
            get { lock (_gate) return _sent.ToList(); }
        }

        public void Send(UserEvent userEvent)
        {
            var now = Interlocked.Increment(ref _inside);
            lock (_gate) MaxConcurrent = Math.Max(MaxConcurrent, now);
            try
            {
                Thread.Sleep(2); // даём шанс параллельному вызову проявиться
                OnSend?.Invoke(userEvent);
                lock (_gate) _sent.Add((userEvent.UserId, userEvent.FullName));
            }
            finally
            {
                Interlocked.Decrement(ref _inside);
            }
        }
    }

    private static Task<string?> Name(string? name) => Task.FromResult(name);

    private static List<UserEvent> Events(params long[] ids) =>
        ids.Select(id => new UserEvent { UserId = id }).ToList();

    // ---------- аргументы ----------

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var db = new FakeDb(_ => Name("x"));
        var cache = new FakeCache(_ => Name("x"));
        var sender = new FakeSender();

        Assert.Throws<ArgumentNullException>(() => new UserEnricher(null!, cache, sender));
        Assert.Throws<ArgumentNullException>(() => new UserEnricher(db, null!, sender));
        Assert.Throws<ArgumentNullException>(() => new UserEnricher(db, cache, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new UserEnricher(db, cache, sender, 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NullEvents_Throw_AndNothingIsCalled()
    {
        var db = new FakeDb(_ => Name("x"));
        var cache = new FakeCache(_ => Name("x"));
        var sender = new FakeSender();
        var enricher = new UserEnricher(db, cache, sender);

        await Assert.ThrowsAsync<ArgumentNullException>(() => enricher.EnrichAsync(null!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() =>
            enricher.EnrichAsync([new UserEvent { UserId = 1 }, null!]));

        Assert.Equal(0, cache.TotalCalls);
        Assert.Equal(0, db.TotalCalls);
        Assert.Empty(sender.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyEvents_ReturnEmptyReport()
    {
        var db = new FakeDb(_ => Name("x"));
        var cache = new FakeCache(_ => Name("x"));
        var sender = new FakeSender();

        var report = await new UserEnricher(db, cache, sender).EnrichAsync([]);

        Assert.Equal(0, report.SentCount);
        Assert.Empty(report.NotFoundUserIds);
        Assert.Empty(report.FailedUserIds);
        Assert.Equal(0, cache.TotalCalls);
        Assert.Empty(sender.Sent);
    }

    // ---------- кэш и БД ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task CacheHit_DbIsNotCalled()
    {
        var db = new FakeDb(_ => Name("from db"));
        var cache = new FakeCache(id => Name($"cached {id}"));
        var sender = new FakeSender();

        var report = await new UserEnricher(db, cache, sender).EnrichAsync(Events(1, 2));

        Assert.Equal(2, report.SentCount);
        Assert.Equal([(1L, "cached 1"), (2L, "cached 2")], sender.Sent);
        Assert.Equal(0, db.TotalCalls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CacheMiss_NullOrEmpty_FallsBackToDb()
    {
        var db = new FakeDb(id => Name($"db {id}"));
        var cache = new FakeCache(id => Name(id == 1 ? null : ""));
        var sender = new FakeSender();

        var report = await new UserEnricher(db, cache, sender).EnrichAsync(Events(1, 2));

        Assert.Equal(2, report.SentCount);
        Assert.Equal([(1L, "db 1"), (2L, "db 2")], sender.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CacheFailure_SyncOrAsync_FallsBackToDb()
    {
        var db = new FakeDb(id => Name($"db {id}"));
        var cache = new FakeCache(id => id == 1
            ? throw new InvalidOperationException("sync")
            : Task.FromException<string?>(new TimeoutException("async")));
        var sender = new FakeSender();

        var report = await new UserEnricher(db, cache, sender).EnrichAsync(Events(1, 2));

        Assert.Equal(2, report.SentCount);
        Assert.Equal([(1L, "db 1"), (2L, "db 2")], sender.Sent);
        Assert.Empty(report.FailedUserIds);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NotFoundAndDbFailure_AreReported_OthersAreSent()
    {
        var db = new FakeDb(id => id switch
        {
            2 => Name(null),
            3 => Name(""),
            4 => Task.FromException<string?>(new InvalidOperationException()),
            5 => throw new InvalidOperationException(),
            _ => Name($"db {id}"),
        });
        var cache = new FakeCache(_ => Name(null));
        var sender = new FakeSender();

        var report = await new UserEnricher(db, cache, sender)
            .EnrichAsync(Events(5, 3, 1, 4, 2, 6));

        Assert.Equal(2, report.SentCount);
        Assert.Equal([(1L, "db 1"), (6L, "db 6")], sender.Sent);
        Assert.Equal([3L, 2L], report.NotFoundUserIds);
        Assert.Equal([5L, 4L], report.FailedUserIds);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SameUser_IsLookedUpOnce()
    {
        var db = new FakeDb(id => Name($"db {id}"));
        var cache = new FakeCache(id => Name(id == 1 ? "cached 1" : null));
        var sender = new FakeSender();

        var report = await new UserEnricher(db, cache, sender)
            .EnrichAsync(Events(1, 2, 1, 2, 2, 1));

        Assert.Equal(6, report.SentCount);
        Assert.Equal(1, cache.Calls[1]);
        Assert.Equal(1, cache.Calls[2]);
        Assert.False(db.Calls.ContainsKey(1));
        Assert.Equal(1, db.Calls[2]);
    }

    // ---------- параллельность ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentUsers_AreLookedUpInParallel()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var db = new FakeDb(_ => Name("never"));
        var cache = new FakeCache(async id => { await gate.Task; return $"cached {id}"; });
        var sender = new FakeSender();

        var run = new UserEnricher(db, cache, sender, maxDegreeOfParallelism: 8)
            .EnrichAsync(Events(1, 2, 3));

        await TestWait.Until(() => cache.TotalCalls == 3, "lookups did not start in parallel");
        Assert.Empty(sender.Sent);

        gate.SetResult();
        var report = await run.WaitAsync(Short);

        Assert.Equal(3, report.SentCount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MaxDegreeOfParallelism_IsRespected()
    {
        var inside = 0;
        var max = 0;
        var maxLock = new object();

        async Task<string?> Slow(long id)
        {
            var now = Interlocked.Increment(ref inside);
            lock (maxLock) max = Math.Max(max, now);
            await Task.Delay(20);
            Interlocked.Decrement(ref inside);
            return null;
        }

        var cache = new FakeCache(Slow);
        var db = new FakeDb(async id => { await Slow(id); return $"db {id}"; });
        var sender = new FakeSender();

        var report = await new UserEnricher(db, cache, sender, maxDegreeOfParallelism: 2)
            .EnrichAsync(Events(1, 2, 3, 4, 5, 6, 7, 8));

        Assert.Equal(8, report.SentCount);
        Assert.InRange(max, 1, 2);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Events_AreSentInInputOrder_AndNeverConcurrently()
    {
        var gates = new ConcurrentDictionary<long, TaskCompletionSource<string?>>();
        TaskCompletionSource<string?> Gate(long id) =>
            gates.GetOrAdd(id, _ => new(TaskCreationOptions.RunContinuationsAsynchronously));

        var cache = new FakeCache(id => Gate(id).Task);
        var db = new FakeDb(_ => Name("never"));
        var sender = new FakeSender();

        var run = new UserEnricher(db, cache, sender).EnrichAsync(Events(3, 1, 3, 2, 1, 4));

        await TestWait.Until(() => cache.TotalCalls == 4, "lookups did not start");
        foreach (var id in new long[] { 4, 2, 1, 3 })
            Gate(id).SetResult($"name {id}");

        await run.WaitAsync(Short);

        Assert.Equal([3L, 1L, 3L, 2L, 1L, 4L], sender.Sent.Select(s => s.UserId));
        Assert.All(sender.Sent, s => Assert.Equal($"name {s.UserId}", s.FullName));
        Assert.Equal(1, sender.MaxConcurrent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SendFailure_Propagates_AndStopsSending()
    {
        var cache = new FakeCache(id => Name($"cached {id}"));
        var db = new FakeDb(_ => Name("never"));
        var sender = new FakeSender
        {
            OnSend = e => { if (e.UserId == 2) throw new InvalidOperationException("broker down"); },
        };

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new UserEnricher(db, cache, sender).EnrichAsync(Events(1, 2, 3)));

        Assert.Equal([1L], sender.Sent.Select(s => s.UserId));
    }

    // ---------- отмена ----------

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_NothingIsCalled()
    {
        var cache = new FakeCache(id => Name($"cached {id}"));
        var db = new FakeDb(_ => Name("db"));
        var sender = new FakeSender();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new UserEnricher(db, cache, sender)
                .EnrichAsync(Events(1, 2), new CancellationToken(canceled: true)));

        Assert.Equal(0, cache.TotalCalls);
        Assert.Equal(0, db.TotalCalls);
        Assert.Empty(sender.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelWhileDbHangs_ThrowsQuickly_AndSendsNothing()
    {
        var hang = new TaskCompletionSource<string?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var cache = new FakeCache(id => Name(id == 1 ? "cached 1" : null));
        var db = new FakeDb(_ => hang.Task); // интерфейс не принимает токен и никогда не завершится
        var sender = new FakeSender();
        using var cts = new CancellationTokenSource();

        var run = new UserEnricher(db, cache, sender).EnrichAsync(Events(1, 2), cts.Token);

        await TestWait.Until(() => db.TotalCalls == 1, "db was not called");
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
        Assert.Empty(sender.Sent);
    }
}
