using Tasks.InterviewTasks.Task106_CheckpointSync;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task106_UserSyncTests
{
    private const int TimeoutMs = 10_000;

    /// <summary>API по словарю: курсор -> страница. Курсор null — первая страница.</summary>
    private sealed class FakeApi(Dictionary<string, Page> pages, Page first) : IExternalUserApi
    {
        public List<string?> Requested { get; } = [];
        public Func<string?, CancellationToken, Task>? Before { get; set; }

        public async Task<Page> GetPage(string? cursor, CancellationToken cancellationToken)
        {
            lock (Requested) Requested.Add(cursor);
            if (Before is not null) await Before(cursor, cancellationToken);
            return cursor is null ? first : pages[cursor];
        }
    }

    private sealed class FakeStore(List<string> log) : ILocalUserStore
    {
        public List<string> Ids { get; } = [];
        public Func<IReadOnlyList<ExternalUser>, Task>? Handler { get; set; }
        public CancellationToken LastToken;

        public async Task Upsert(IReadOnlyList<ExternalUser> users, CancellationToken cancellationToken)
        {
            LastToken = cancellationToken;
            if (Handler is not null) await Handler(users);
            log.Add($"upsert:{string.Join(",", users.Select(u => u.Id))}");
            Ids.AddRange(users.Select(u => u.Id));
        }
    }

    private sealed class FakeCheckpoints(List<string> log, string? initial = null) : ICheckpointStore
    {
        public string? Current { get; private set; } = initial;

        public Task<string?> Load() => Task.FromResult(Current);

        public Task Save(string? cursor)
        {
            log.Add($"save:{cursor ?? "null"}");
            Current = cursor;
            return Task.CompletedTask;
        }
    }

    private static ExternalUser U(string id) => new(id, $"{id}@crm");

    private static Page P(string? next, params string[] ids) => new(ids.Select(U).ToList(), next);

    /// <summary>Три страницы: [a,b] -> c2 -> [c] -> c3 -> [d,e] -> конец.</summary>
    private static FakeApi ThreePages() => new(
        new Dictionary<string, Page> { ["c2"] = P("c3", "c"), ["c3"] = P(null, "d", "e") },
        P("c2", "a", "b"));

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var log = new List<string>();
        var api = ThreePages();
        var store = new FakeStore(log);
        var cp = new FakeCheckpoints(log);

        Assert.Throws<ArgumentNullException>(() => new UserSync(null!, store, cp));
        Assert.Throws<ArgumentNullException>(() => new UserSync(api, null!, cp));
        Assert.Throws<ArgumentNullException>(() => new UserSync(api, store, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new UserSync(api, store, cp, maxPages: 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FullRun_UpsertsEachPage_ThenSavesCursor()
    {
        var log = new List<string>();
        var api = ThreePages();
        var store = new FakeStore(log);
        var cp = new FakeCheckpoints(log);

        var report = await new UserSync(api, store, cp).RunAsync();

        Assert.Equal(new SyncReport(3, 5, true), report);
        Assert.Equal(["upsert:a,b", "save:c2", "upsert:c", "save:c3", "upsert:d,e", "save:null"], log);
        Assert.Equal([null, "c2", "c3"], api.Requested);
        Assert.Null(cp.Current);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ResumesFromCheckpoint()
    {
        var log = new List<string>();
        var api = ThreePages();
        var store = new FakeStore(log);

        var report = await new UserSync(api, store, new FakeCheckpoints(log, initial: "c3")).RunAsync();

        Assert.Equal(new SyncReport(1, 2, true), report);
        Assert.Equal(["c3"], api.Requested);
        Assert.Equal(["d", "e"], store.Ids);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyPage_NoUpsert_ButCursorMoves()
    {
        var log = new List<string>();
        var api = new FakeApi(new() { ["c2"] = P(null, "x") }, P("c2"));

        var report = await new UserSync(api, new FakeStore(log), new FakeCheckpoints(log)).RunAsync();

        Assert.Equal(new SyncReport(2, 1, true), report);
        Assert.Equal(["save:c2", "upsert:x", "save:null"], log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UpsertFailure_Propagates_CheckpointStaysOnLastGoodPage()
    {
        var log = new List<string>();
        var store = new FakeStore(log)
        {
            Handler = users => users[0].Id == "c" ? Task.FromException(new TimeoutException()) : Task.CompletedTask,
        };
        var cp = new FakeCheckpoints(log);

        await Assert.ThrowsAsync<TimeoutException>(() => new UserSync(ThreePages(), store, cp).RunAsync());

        Assert.Equal("c2", cp.Current);

        // Следующий запуск продолжает с упавшей страницы.
        store.Handler = null;
        var api = ThreePages();
        var report = await new UserSync(api, store, cp).RunAsync();
        Assert.Equal(["c2", "c3"], api.Requested);
        Assert.Equal(new SyncReport(2, 3, true), report);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ApiFailure_Propagates_CheckpointUnchanged()
    {
        var log = new List<string>();
        var api = ThreePages();
        api.Before = (cursor, _) => cursor == "c3" ? Task.FromException(new HttpRequestException()) : Task.CompletedTask;
        var cp = new FakeCheckpoints(log);

        await Assert.ThrowsAsync<HttpRequestException>(() => new UserSync(api, new FakeStore(log), cp).RunAsync());

        Assert.Equal("c3", cp.Current);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CursorLoop_IsDetected_PageNotWritten()
    {
        var log = new List<string>();
        // c2 -> c3 -> c2 (петля)
        var api = new FakeApi(new() { ["c2"] = P("c3", "b"), ["c3"] = P("c2", "c") }, P("c2", "a"));
        var cp = new FakeCheckpoints(log);
        var store = new FakeStore(log);

        await Assert.ThrowsAsync<InvalidOperationException>(() => new UserSync(api, store, cp).RunAsync());

        Assert.Equal(["a", "b"], store.Ids);
        Assert.Equal("c3", cp.Current);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CursorPointingToItself_IsDetected()
    {
        var log = new List<string>();
        var api = new FakeApi(new() { ["c2"] = P("c2", "b") }, P(null));
        var cp = new FakeCheckpoints(log, initial: "c2");

        await Assert.ThrowsAsync<InvalidOperationException>(() => new UserSync(api, new FakeStore(log), cp).RunAsync());

        Assert.Empty(log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MaxPages_StopsAndContinuesNextRun()
    {
        var log = new List<string>();
        var cp = new FakeCheckpoints(log);
        var store = new FakeStore(log);

        var first = await new UserSync(ThreePages(), store, cp, maxPages: 2).RunAsync();
        Assert.Equal(new SyncReport(2, 3, false), first);
        Assert.Equal("c3", cp.Current);

        var second = await new UserSync(ThreePages(), store, cp, maxPages: 2).RunAsync();
        Assert.Equal(new SyncReport(1, 2, true), second);
        Assert.Equal(["a", "b", "c", "d", "e"], store.Ids);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_StopsBetweenPages_TokenReachesDependencies()
    {
        var log = new List<string>();
        using var cts = new CancellationTokenSource();
        var api = ThreePages();
        var store = new FakeStore(log)
        {
            Handler = users =>
            {
                if (users[0].Id == "c") cts.Cancel(); // отмена после второй страницы
                return Task.CompletedTask;
            },
        };
        var cp = new FakeCheckpoints(log);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new UserSync(api, store, cp).RunAsync(cts.Token));

        Assert.Equal(cts.Token, store.LastToken);
        Assert.Equal([null, "c2"], api.Requested);
        Assert.Equal("c3", cp.Current);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_NothingCalled()
    {
        var log = new List<string>();
        var api = ThreePages();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new UserSync(api, new FakeStore(log), new FakeCheckpoints(log)).RunAsync(new CancellationToken(canceled: true)));

        Assert.Empty(api.Requested);
        Assert.Empty(log);
    }
}
