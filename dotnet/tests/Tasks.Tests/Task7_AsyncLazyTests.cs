using Tasks.Task7_AsyncLazy;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task7_AsyncLazyTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    // ------------------------------------------------------------- аргументы

    [Fact]
    public void Ctor_NullFactory_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => new AsyncLazy<int>(null!));
    }

    // --------------------------------------------------------------- базовое

    [Fact]
    public void Ctor_DoesNotCallFactory()
    {
        var calls = 0;

        var lazy = new AsyncLazy<int>(() => Task.FromResult(++calls));

        Assert.Equal(0, calls);
        Assert.False(lazy.IsValueCreated);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task GetValue_ReturnsFactoryResult()
    {
        var lazy = new AsyncLazy<string>(async () =>
        {
            await Task.Yield();
            return "config";
        });

        Assert.Equal("config", await lazy.GetValueAsync());
        Assert.True(lazy.IsValueCreated);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SequentialCalls_CallFactoryOnce()
    {
        var calls = 0;
        var lazy = new AsyncLazy<int>(() => Task.FromResult(Interlocked.Increment(ref calls)));

        Assert.Equal(1, await lazy.GetValueAsync());
        Assert.Equal(1, await lazy.GetValueAsync());
        Assert.Equal(1, await lazy.GetValueAsync());
        Assert.Equal(1, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentCalls_ShareOneFactoryCall()
    {
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var lazy = new AsyncLazy<int>(async () =>
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        });

        var callers = Enumerable.Range(0, 100)
            .Select(_ => Task.Run(() => lazy.GetValueAsync()))
            .ToArray();

        await TestWait.Until(() => Volatile.Read(ref calls) > 0);
        await Task.Delay(100); // даём остальным шанс (ошибочно) вызвать фабрику
        Assert.False(lazy.IsValueCreated);

        gate.SetResult(42);
        var results = await Task.WhenAll(callers).WaitAsync(Short);

        Assert.All(results, r => Assert.Equal(42, r));
        Assert.Equal(1, calls);
        Assert.True(lazy.IsValueCreated);
    }

    // ------------------------------------------------------------------ ошибки

    [Fact(Timeout = TimeoutMs)]
    public async Task FactoryException_IsPropagated_AndNotCached()
    {
        var calls = 0;
        var lazy = new AsyncLazy<int>(async () =>
        {
            await Task.Yield();
            if (Interlocked.Increment(ref calls) == 1)
                throw new InvalidOperationException("network glitch");
            return 7;
        });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => lazy.GetValueAsync());
        Assert.Equal("network glitch", ex.Message);
        Assert.False(lazy.IsValueCreated);

        // Вторая попытка — успешная, и она запоминается
        Assert.Equal(7, await lazy.GetValueAsync());
        Assert.Equal(7, await lazy.GetValueAsync());
        Assert.Equal(2, calls);
        Assert.True(lazy.IsValueCreated);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronousFactoryException_IsPropagated_AndNotCached()
    {
        var calls = 0;
        var lazy = new AsyncLazy<int>(() =>
        {
            if (Interlocked.Increment(ref calls) == 1)
                throw new FormatException("bad config"); // бросает ДО возврата Task
            return Task.FromResult(5);
        });

        await Assert.ThrowsAsync<FormatException>(() => lazy.GetValueAsync());

        Assert.Equal(5, await lazy.GetValueAsync().WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CanceledFactoryTask_IsPropagated_AndNotCached()
    {
        var calls = 0;
        var lazy = new AsyncLazy<int>(() =>
            Interlocked.Increment(ref calls) == 1
                ? Task.FromCanceled<int>(new CancellationToken(canceled: true))
                : Task.FromResult(5));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => lazy.GetValueAsync());

        Assert.Equal(5, await lazy.GetValueAsync().WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FactoryException_IsReceivedByAllConcurrentWaiters()
    {
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var lazy = new AsyncLazy<int>(async () =>
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        });

        var callers = Enumerable.Range(0, 20).Select(_ => lazy.GetValueAsync()).ToArray();
        gate.SetException(new TimeoutException());

        foreach (var caller in callers)
            await Assert.ThrowsAsync<TimeoutException>(() => caller.WaitAsync(Short));
        Assert.Equal(1, calls);
    }

    // ------------------------------------------------------------------ отмена

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_Throws_WithoutCallingFactory()
    {
        var calls = 0;
        var lazy = new AsyncLazy<int>(() => Task.FromResult(Interlocked.Increment(ref calls)));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            lazy.GetValueAsync(new CancellationToken(canceled: true)));

        Assert.Equal(0, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancellation_DoesNotCancelFactory_ForOthers()
    {
        var gate = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var lazy = new AsyncLazy<int>(async () =>
        {
            Interlocked.Increment(ref calls);
            return await gate.Task;
        });

        using var cts = new CancellationTokenSource();
        var impatient = lazy.GetValueAsync(cts.Token);  // этот вызов и запустил фабрику
        var patient = lazy.GetValueAsync();

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => impatient.WaitAsync(Short));
        Assert.False(patient.IsCompleted);

        gate.SetResult(9);
        Assert.Equal(9, await patient.WaitAsync(Short));

        // Значение запомнилось — фабрика не вызывается повторно
        Assert.Equal(9, await lazy.GetValueAsync());
        Assert.Equal(1, calls);
    }

    // ---------------------------------------------------------- без deadlock

    [Fact(Timeout = TimeoutMs)]
    public async Task Factory_CanDependOnAnotherAsyncLazy()
    {
        var settings = new AsyncLazy<string>(async () =>
        {
            await Task.Yield();
            return "https://api";
        });
        var client = new AsyncLazy<string>(async () => $"client for {await settings.GetValueAsync()}");

        Assert.Equal("client for https://api", await client.GetValueAsync().WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SlowSynchronousFactoryPart_DoesNotBlockOtherCallersUnderLock()
    {
        // Синхронная часть фабрики долго работает. Если фабрика вызывается под lock'ом,
        // второй вызывающий будет заблокирован на этом lock'е, а не асинхронно ждать.
        using var inFactory = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();
        var lazy = new AsyncLazy<int>(() =>
        {
            inFactory.Set();
            release.Wait(Short);   // синхронная работа (до возврата Task)
            return Task.FromResult(1);
        });

        var first = StartNew(() => lazy.GetValueAsync());
        Assert.True(inFactory.Wait(Short));

        // Второй вызов должен сразу вернуть (незавершённую) задачу, а не повиснуть
        var getSecond = StartNew(() => lazy.GetValueAsync());
        var returned = await Task.WhenAny(getSecond, Task.Delay(1_000));
        release.Set();

        Assert.Same(getSecond, returned);
        Assert.Equal(1, await await getSecond);
        Assert.Equal(1, await await first);
    }

    // В отличие от Task.Run, НЕ разворачивает Task<Task<T>>: внешняя задача завершается,
    // как только GetValueAsync вернул управление, а не когда готово значение.
    private static Task<Task<int>> StartNew(Func<Task<int>> action) =>
        Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.DenyChildAttach, TaskScheduler.Default);
}
