using Tasks.CodeReview.Task154_ProfileCache;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task154_ProfileCacheTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Loader : IProfileLoader
    {
        public readonly List<TaskCompletionSource<Profile>> Calls = [];

        public Task<Profile> LoadAsync(string login, CancellationToken cancellationToken)
        {
            var source = new TaskCompletionSource<Profile>(TaskCreationOptions.RunContinuationsAsynchronously);
            cancellationToken.Register(() => source.TrySetCanceled(cancellationToken));
            lock (Calls) Calls.Add(source);
            return source.Task;
        }

        public int Count { get { lock (Calls) return Calls.Count; } }

        public async Task Complete(int index, int version = 1)
        {
            await TestWait.Until(() => Count > index);
            Calls[index].TrySetResult(new Profile("ann", version));
        }
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Логин_без_учёта_регистра()
    {
        var loader = new Loader();
        var cache = new ProfileCache(loader);
        var first = cache.GetAsync("ann");
        await loader.Complete(0);
        await first;

        var second = cache.GetAsync("ANN");

        await TestWait.Until(() => second.IsCompleted || loader.Count > 1);
        Assert.Equal(1, loader.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Одновременные_запросы_грузят_один_раз()
    {
        var loader = new Loader();
        var cache = new ProfileCache(loader);

        var first = cache.GetAsync("ann");
        var second = cache.GetAsync("ann");
        await loader.Complete(0);
        await Task.Delay(50);

        Assert.Equal(1, loader.Count);
        Assert.Same(await first, await second);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Отмена_одного_ждущего_не_роняет_остальных()
    {
        var loader = new Loader();
        var cache = new ProfileCache(loader);
        using var cts = new CancellationTokenSource();
        var first = cache.GetAsync("ann", cts.Token);
        var second = cache.GetAsync("ann");

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first);
        await loader.Complete(0);

        await second;
        Assert.Equal(1, loader.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Invalidate_во_время_загрузки()
    {
        var loader = new Loader();
        var cache = new ProfileCache(loader);
        var first = cache.GetAsync("ann");
        await TestWait.Until(() => loader.Count == 1);

        cache.Invalidate("ann");
        await loader.Complete(0, version: 1);
        await first;
        var second = cache.GetAsync("ann");
        await TestWait.Until(() => second.IsCompleted || loader.Count == 2);

        Assert.Equal(2, loader.Count);
        await loader.Complete(1, version: 2);
        Assert.Equal(2, (await second).Version);
    }
}
