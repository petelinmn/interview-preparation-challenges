using System.Runtime.CompilerServices;
using Tasks.CodeReview.Task159_PriceImport;

namespace Tasks.Tests;

public class Task159_PriceImportTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Source(params string[] lines) : ILineSource
    {
        private int _next;
        public bool Disposed;

        public string? ReadLine() => _next < lines.Length ? lines[_next++] : null;

        public void Dispose() => Disposed = true;
    }

    private sealed class Store : IPriceStore
    {
        public readonly List<string> Saved = [];
        public bool Fail;

        public Task SaveAsync(string sku, decimal price, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (Fail) Explode();
            Saved.Add($"{sku}={price}");
            return Task.CompletedTask;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Explode() => throw new IOException("диск");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Плохие_строки_по_номерам()
    {
        var store = new Store();

        var bad = await new PriceImporter(store).ImportAsync(new Source("a;1", "", "b;-1", "c;2;3", "d;x"));

        Assert.Equal([3, 4, 5], bad);
        Assert.Single(store.Saved);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Ошибка_хранилища_закрывает_источник()
    {
        var source = new Source("a;1");

        await Assert.ThrowsAsync<IOException>(() => new PriceImporter(new Store { Fail = true }).ImportAsync(source));

        Assert.True(source.Disposed);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Стек_исключения_сохраняется()
    {
        var error = await Assert.ThrowsAsync<IOException>(
            () => new PriceImporter(new Store { Fail = true }).ImportAsync(new Source("a;1")));

        Assert.Contains("Explode", error.StackTrace);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Отмена_пробрасывается()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => new PriceImporter(new Store()).ImportAsync(new Source("a;1"), cts.Token));
    }
}
