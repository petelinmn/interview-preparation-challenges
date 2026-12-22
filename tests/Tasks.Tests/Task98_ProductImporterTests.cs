using System.Runtime.CompilerServices;
using Tasks.InterviewTasks.Task98_BatchImport;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task98_ProductImporterTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    private sealed class FakeRepository : IProductRepository
    {
        private readonly object _gate = new();
        private readonly List<IReadOnlyList<ProductRow>> _calls = [];
        private readonly List<IReadOnlyList<ProductRow>> _snapshots = [];
        private int _inside;

        public Func<IReadOnlyList<ProductRow>, int, CancellationToken, Task>? Handler { get; init; }
        public int MaxConcurrent { get; private set; }

        /// <summary>Ссылки на списки, переданные в InsertBatch (как их сохранил бы репозиторий).</summary>
        public IReadOnlyList<IReadOnlyList<ProductRow>> Calls { get { lock (_gate) return _calls.ToList(); } }

        /// <summary>Копии содержимого на момент вызова.</summary>
        public IReadOnlyList<IReadOnlyList<ProductRow>> Snapshots { get { lock (_gate) return _snapshots.ToList(); } }

        public int CallCount { get { lock (_gate) return _calls.Count; } }

        public async Task InsertBatch(IReadOnlyList<ProductRow> batch, CancellationToken cancellationToken)
        {
            int callIndex;
            lock (_gate)
            {
                callIndex = _calls.Count;
                _calls.Add(batch);
                _snapshots.Add(batch.ToList());
                MaxConcurrent = Math.Max(MaxConcurrent, ++_inside);
            }
            try
            {
                if (Handler is not null)
                    await Handler(batch, callIndex, cancellationToken);
                else
                    await Task.Yield();
            }
            finally
            {
                lock (_gate) _inside--;
            }
        }
    }

    private static ProductRow Row(int i) => new($"SKU-{i}", $"Product {i}", i);

    private static async IAsyncEnumerable<ProductRow> Source(
        IEnumerable<ProductRow> rows,
        [EnumeratorCancellation] CancellationToken ct = default)
    {
        foreach (var row in rows)
        {
            ct.ThrowIfCancellationRequested();
            await Task.Yield();
            yield return row;
        }
    }

    private static IEnumerable<ProductRow> Rows(int count) => Enumerable.Range(1, count).Select(Row);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new ProductImporter(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProductImporter(new FakeRepository(), 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NullRows_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => new ProductImporter(new FakeRepository()).ImportAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptySource_NoInsert()
    {
        var repo = new FakeRepository();

        var report = await new ProductImporter(repo, 3).ImportAsync(Source([]));

        Assert.Equal(0, report.Imported);
        Assert.Empty(report.Rejected);
        Assert.Empty(report.FailedRows);
        Assert.Equal(0, repo.CallCount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SplitsIntoBatches_LastOnePartial()
    {
        var repo = new FakeRepository();

        var report = await new ProductImporter(repo, 3).ImportAsync(Source(Rows(7)));

        Assert.Equal(7, report.Imported);
        Assert.Equal([3, 3, 1], repo.Snapshots.Select(b => b.Count));
        Assert.Equal(Rows(7), repo.Snapshots.SelectMany(b => b));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExactMultiple_NoEmptyTrailingBatch()
    {
        var repo = new FakeRepository();

        await new ProductImporter(repo, 3).ImportAsync(Source(Rows(6)));

        Assert.Equal([3, 3], repo.Snapshots.Select(b => b.Count));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BatchesAreNewLists_NotReusedBuffers()
    {
        var repo = new FakeRepository();

        await new ProductImporter(repo, 2).ImportAsync(Source(Rows(5)));

        // Репозиторий сохранил ссылки: после импорта они должны содержать то же, что и в момент вызова.
        Assert.Equal(repo.Snapshots, repo.Calls.Select(b => (IReadOnlyList<ProductRow>)b.ToList()));
        Assert.Equal(3, repo.Calls.Distinct(ReferenceEqualityComparer.Instance).Count());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReadsLazily_FirstBatchWrittenBeforeSourceEnds()
    {
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var repo = new FakeRepository();

        async IAsyncEnumerable<ProductRow> Endless()
        {
            yield return Row(1);
            yield return Row(2);
            await release.Task; // источник «тормозит» после первой пачки
            yield return Row(3);
        }

        var run = new ProductImporter(repo, 2).ImportAsync(Endless());

        await TestWait.Until(() => repo.CallCount == 1, "first batch should be written before the source is finished");
        release.SetResult();

        var report = await run.WaitAsync(Short);
        Assert.Equal(3, report.Imported);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidRows_AreRejectedWithReasons()
    {
        var rows = new ProductRow[]
        {
            new("A", "Apple", 10),     // 1 ok
            new(" ", "Blank", 10),     // 2 empty sku
            new("B", "", 10),          // 3 empty name
            new("C", "Cherry", 0),     // 4 invalid price
            new("a", "Apple again", 5),// 5 duplicate (регистр не важен)
            new("D", "Date", -1),      // 6 invalid price
            new("", "", 0),            // 7 empty sku (первая причина)
            new("E", "Elder", 3),      // 8 ok
        };
        var repo = new FakeRepository();

        var report = await new ProductImporter(repo, 10).ImportAsync(Source(rows));

        Assert.Equal(2, report.Imported);
        Assert.Equal(
            [
                new RejectedRow(2, RejectReasons.EmptySku),
                new RejectedRow(3, RejectReasons.EmptyName),
                new RejectedRow(4, RejectReasons.InvalidPrice),
                new RejectedRow(5, RejectReasons.DuplicateSku),
                new RejectedRow(6, RejectReasons.InvalidPrice),
                new RejectedRow(7, RejectReasons.EmptySku),
            ],
            report.Rejected);
        Assert.Equal(["A", "E"], repo.Snapshots.SelectMany(b => b).Select(r => r.Sku));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidRowsDoNotTakePlaceInBatch()
    {
        var rows = new ProductRow[] { Row(1), new("", "x", 1), Row(2), Row(3) };
        var repo = new FakeRepository();

        await new ProductImporter(repo, 2).ImportAsync(Source(rows));

        Assert.Equal([2, 1], repo.Snapshots.Select(b => b.Count));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedBatch_IsRetriedOnce_ThenSucceeds()
    {
        var repo = new FakeRepository
        {
            Handler = (_, call, _) => call == 0 ? Task.FromException(new TimeoutException()) : Task.CompletedTask,
        };

        var report = await new ProductImporter(repo, 2).ImportAsync(Source(Rows(3)));

        Assert.Equal(3, report.Imported);
        Assert.Empty(report.FailedRows);
        Assert.Equal(3, repo.CallCount); // 1-я пачка дважды + 2-я
        Assert.Equal(repo.Snapshots[0], repo.Snapshots[1]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BatchFailingTwice_IsReported_AndImportContinues()
    {
        // Пачка 2 (строки 3-4) падает обе попытки, остальные проходят.
        var repo = new FakeRepository
        {
            Handler = (batch, _, _) => batch[0].Sku == "SKU-3"
                ? throw new InvalidOperationException("db down")
                : Task.CompletedTask,
        };
        var rows = new ProductRow[] { Row(1), Row(2), new("", "bad", 1), Row(3), Row(4), Row(5) };

        var report = await new ProductImporter(repo, 2).ImportAsync(Source(rows));

        Assert.Equal(3, report.Imported);
        Assert.Equal([4, 5], report.FailedRows);
        Assert.Equal([new RejectedRow(3, RejectReasons.EmptySku)], report.Rejected);
        Assert.Equal(4, repo.CallCount); // 1 + 2 попытки + 1
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Batches_AreWrittenSequentially()
    {
        var repo = new FakeRepository { Handler = (_, _, _) => Task.Delay(10) };

        await new ProductImporter(repo, 1).ImportAsync(Source(Rows(5)));

        Assert.Equal(1, repo.MaxConcurrent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_DuringInsert_IsNotRetried_AndPropagates()
    {
        using var cts = new CancellationTokenSource();
        var repo = new FakeRepository
        {
            Handler = (_, _, ct) => Task.Delay(Timeout.Infinite, ct),
        };

        var run = new ProductImporter(repo, 2).ImportAsync(Source(Rows(4)), cts.Token);
        await TestWait.Until(() => repo.CallCount == 1);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
        Assert.Equal(1, repo.CallCount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_ReachesSource()
    {
        using var cts = new CancellationTokenSource();
        var repo = new FakeRepository();
        CancellationToken seen = default;

        async IAsyncEnumerable<ProductRow> Spy([EnumeratorCancellation] CancellationToken ct = default)
        {
            seen = ct;
            await Task.Yield();
            yield return Row(1);
        }

        await new ProductImporter(repo, 2).ImportAsync(Spy(), cts.Token);

        Assert.True(seen.CanBeCanceled, "token should be passed to the source via WithCancellation");
        cts.Cancel();
        Assert.True(seen.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceled_NothingIsWritten()
    {
        var repo = new FakeRepository();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new ProductImporter(repo, 2).ImportAsync(Source(Rows(3)), new CancellationToken(canceled: true)));

        Assert.Equal(0, repo.CallCount);
    }
}
