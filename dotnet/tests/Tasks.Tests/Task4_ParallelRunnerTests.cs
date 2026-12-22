using System.Collections.Concurrent;
using Tasks.Task4_ParallelRunner;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task4_ParallelRunnerTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    // ------------------------------------------------------------- аргументы

    [Fact]
    public async Task NullSource_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            ParallelRunner.RunAsync<int, int>(null!, (x, _) => Task.FromResult(x), 1));
    }

    [Fact]
    public async Task NullBody_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            ParallelRunner.RunAsync<int, int>([1], null!, 1));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task InvalidDegreeOfParallelism_Throws(int dop)
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() =>
            ParallelRunner.RunAsync([1], (x, _) => Task.FromResult(x), dop));
    }

    // --------------------------------------------------------------- базовое

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptySource_ReturnsEmptyArray()
    {
        var calls = 0;

        var result = await ParallelRunner.RunAsync(Array.Empty<int>(), (x, _) =>
        {
            Interlocked.Increment(ref calls);
            return Task.FromResult(x);
        }, 4);

        Assert.Empty(result);
        Assert.Equal(0, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ProcessesAllItems()
    {
        var result = await ParallelRunner.RunAsync(Enumerable.Range(1, 10), async (x, _) =>
        {
            await Task.Yield();
            return x * x;
        }, 3);

        Assert.Equal(Enumerable.Range(1, 10).Select(x => x * x), result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Results_AreInSourceOrder_EvenIfCompletedInReverse()
    {
        // Первый элемент самый медленный, последний — самый быстрый
        var items = Enumerable.Range(0, 8).ToArray();

        var result = await ParallelRunner.RunAsync(items, async (x, _) =>
        {
            await Task.Delay(20 * (items.Length - x));
            return $"#{x}";
        }, items.Length);

        Assert.Equal(items.Select(x => $"#{x}"), result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DegreeOfParallelism1_IsSequential()
    {
        var current = 0;
        var max = 0;
        var order = new ConcurrentQueue<int>();

        await ParallelRunner.RunAsync(Enumerable.Range(0, 20), async (x, _) =>
        {
            var now = Interlocked.Increment(ref current);
            InterlockedMax(ref max, now);
            order.Enqueue(x);
            await Task.Delay(1);
            Interlocked.Decrement(ref current);
            return x;
        }, 1);

        Assert.Equal(1, max);
        Assert.Equal(Enumerable.Range(0, 20), order);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronouslyCompletingBody_ManyItems_Works()
    {
        // Тело завершается синхронно — не должно быть ни StackOverflow, ни квадратичной сложности
        const int count = 200_000;

        var result = await ParallelRunner.RunAsync(Enumerable.Range(0, count), (x, _) => Task.FromResult(x + 1), 4)
            .WaitAsync(Short);

        Assert.Equal(count, result.Length);
        Assert.Equal(1, result[0]);
        Assert.Equal(count, result[^1]);
    }

    // ------------------------------------------------------------- параллелизм

    [Fact(Timeout = TimeoutMs)]
    public async Task NeverExceedsDegreeOfParallelism()
    {
        const int dop = 4;
        var current = 0;
        var max = 0;
        var rnd = new Random(42);
        var delays = Enumerable.Range(0, 100).Select(_ => rnd.Next(1, 10)).ToArray();

        await ParallelRunner.RunAsync(Enumerable.Range(0, delays.Length), async (i, _) =>
        {
            var now = Interlocked.Increment(ref current);
            InterlockedMax(ref max, now);
            await Task.Delay(delays[i]);
            Interlocked.Decrement(ref current);
            return i;
        }, dop);

        Assert.InRange(max, 1, dop);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ActuallyRunsInParallel_UpToDegree()
    {
        // Все вызовы висят на одном gate: если реализация последовательная,
        // параллельно будет 1, и тест упадёт по таймауту ожидания.
        const int dop = 3;
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = 0;

        var run = ParallelRunner.RunAsync(Enumerable.Range(0, 10), async (x, _) =>
        {
            Interlocked.Increment(ref started);
            await gate.Task;
            return x;
        }, dop);

        await TestWait.Until(() => Volatile.Read(ref started) == dop, $"expected {dop} concurrent calls");
        await Task.Delay(100);
        Assert.Equal(dop, Volatile.Read(ref started)); // и не больше

        gate.SetResult();
        Assert.Equal(10, (await run.WaitAsync(Short)).Length);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SlidingWindow_NextItemStarts_AsSoonAsAnyCompletes()
    {
        // dop = 2. Элемент 0 висит, элемент 1 быстрый.
        // Элемент 2 должен стартовать, НЕ дожидаясь элемента 0 (это не пачки по 2).
        var slow = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new ConcurrentDictionary<int, bool>();

        var run = ParallelRunner.RunAsync(Enumerable.Range(0, 4), (x, _) =>
        {
            started[x] = true;
            return x == 0 ? slow.Task : Task.FromResult(x);
        }, 2);

        await TestWait.Until(() => started.ContainsKey(3), "items 2 and 3 should start while item 0 is still running");
        Assert.False(run.IsCompleted);

        slow.SetResult(0);
        Assert.Equal(new[] { 0, 1, 2, 3 }, await run.WaitAsync(Short));
    }

    // ---------------------------------------------------------- работа с source

    [Fact(Timeout = TimeoutMs)]
    public async Task Source_IsEnumeratedOnce()
    {
        var source = new CountingEnumerable(Enumerable.Range(0, 10));

        await ParallelRunner.RunAsync(source, (x, _) => Task.FromResult(x), 3);

        Assert.Equal(1, source.GetEnumeratorCalls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Source_IsPulledLazily_OnlyWhenSlotIsFree()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pulled = 0;

        IEnumerable<int> Source()
        {
            for (var i = 0; i < 100; i++)
            {
                Interlocked.Increment(ref pulled);
                yield return i;
            }
        }

        var started = 0;
        var run = ParallelRunner.RunAsync(Source(), async (x, _) =>
        {
            Interlocked.Increment(ref started);
            await gate.Task;
            return x;
        }, 2);

        await TestWait.Until(() => Volatile.Read(ref started) == 2);
        await Task.Delay(100);

        // Оба слота заняты — новых элементов из source брать не нужно
        Assert.Equal(2, Volatile.Read(ref pulled));

        gate.SetResult();
        await run.WaitAsync(Short);
        Assert.Equal(100, pulled);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Source_IsDisposed()
    {
        var source = new CountingEnumerable(Enumerable.Range(0, 5));

        await ParallelRunner.RunAsync(source, (x, _) => Task.FromResult(x), 2);

        Assert.True(source.EnumeratorDisposed);
    }

    // ------------------------------------------------------------------ ошибки

    [Fact(Timeout = TimeoutMs)]
    public async Task BodyException_IsPropagated_WithOriginalType()
    {
        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ParallelRunner.RunAsync(Enumerable.Range(0, 10), async (x, _) =>
            {
                await Task.Yield();
                if (x == 3) throw new InvalidOperationException("boom");
                return x;
            }, 2).WaitAsync(Short));

        Assert.Equal("boom", ex.Message);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronousBodyException_IsPropagated()
    {
        await Assert.ThrowsAsync<FormatException>(() =>
            ParallelRunner.RunAsync<int, int>(Enumerable.Range(0, 10), (_, _) => throw new FormatException(), 3)
                .WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AfterError_NoNewItemsAreStarted()
    {
        var started = new ConcurrentBag<int>();
        var secondStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ParallelRunner.RunAsync(Enumerable.Range(0, 100), async (x, ct) =>
            {
                started.Add(x);
                if (x == 0)
                {
                    await secondStarted.Task;
                    throw new InvalidOperationException();
                }

                secondStarted.TrySetResult();
                await Task.Delay(Timeout.Infinite, ct); // ждёт отмены
                return x;
            }, 2).WaitAsync(Short));

        Assert.Equal([0, 1], started.Order());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AfterError_InfiniteSource_Terminates()
    {
        static IEnumerable<int> Infinite()
        {
            for (var i = 0; ; i++)
                yield return i;
        }

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ParallelRunner.RunAsync(Infinite(), async (x, _) =>
            {
                await Task.Yield();
                if (x == 50) throw new InvalidOperationException();
                return x;
            }, 4).WaitAsync(Short));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AfterError_RunningCallsSeeCancellation_AndAreAwaited()
    {
        var sawCancellation = false;
        var finishedCleanup = false;
        var secondStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var run = ParallelRunner.RunAsync(Enumerable.Range(0, 2), async (x, ct) =>
        {
            if (x == 0)
            {
                await secondStarted.Task;
                throw new InvalidOperationException("first");
            }

            secondStarted.SetResult();
            try
            {
                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (OperationCanceledException)
            {
                sawCancellation = true;
                await Task.Delay(200);       // "освобождение ресурсов"
                finishedCleanup = true;
                throw;
            }
            return x;
        }, 2);

        await Assert.ThrowsAsync<InvalidOperationException>(() => run.WaitAsync(Short));

        Assert.True(sawCancellation, "token passed to body should be canceled after an error");
        Assert.True(finishedCleanup, "RunAsync must wait for already running calls before throwing");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FirstException_Wins()
    {
        var firstThrown = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            ParallelRunner.RunAsync<int, int>(Enumerable.Range(0, 2), async (x, ct) =>
            {
                if (x == 0)
                {
                    await Task.Delay(20, CancellationToken.None);
                    firstThrown.SetResult();
                    throw new InvalidOperationException("first");
                }

                await firstThrown.Task;
                await Task.Delay(50, CancellationToken.None);
                throw new ArgumentException("second"); // другая ошибка, позже
            }, 2).WaitAsync(Short));

        Assert.Equal("first", ex.Message);
    }

    // ------------------------------------------------------------------ отмена

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCanceledToken_Throws_WithoutCallingBody()
    {
        var calls = 0;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            ParallelRunner.RunAsync(Enumerable.Range(0, 10), (x, _) =>
            {
                Interlocked.Increment(ref calls);
                return Task.FromResult(x);
            }, 2, new CancellationToken(canceled: true)));

        Assert.Equal(0, calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExternalCancellation_StopsProcessing_AndThrows()
    {
        using var cts = new CancellationTokenSource();
        var started = 0;

        var run = ParallelRunner.RunAsync(Enumerable.Range(0, 100), async (x, ct) =>
        {
            Interlocked.Increment(ref started);
            await Task.Delay(Timeout.Infinite, ct);
            return x;
        }, 3, cts.Token);

        await TestWait.Until(() => Volatile.Read(ref started) == 3);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
        Assert.Equal(3, started);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExternalCancellation_WaitsForRunningCalls_EvenIfTheyIgnoreToken()
    {
        using var cts = new CancellationTokenSource();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = 0;

        var run = ParallelRunner.RunAsync(Enumerable.Range(0, 100), async (x, _) =>
        {
            Interlocked.Increment(ref started);
            await gate.Task;          // токен игнорируется
            return x;
        }, 2, cts.Token);

        await TestWait.Until(() => Volatile.Read(ref started) == 2);
        cts.Cancel();
        await Task.Delay(100);

        Assert.False(run.IsCompleted, "RunAsync must not return while calls are still running");

        gate.SetResult();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run.WaitAsync(Short));
        Assert.Equal(2, started);
    }

    // ---------------------------------------------------------------- стресс

    [Fact(Timeout = TimeoutMs)]
    public async Task Stress_ManyItems_CorrectResultsAndBound()
    {
        const int dop = 8;
        var current = 0;
        var max = 0;

        var result = await ParallelRunner.RunAsync(Enumerable.Range(0, 5_000), async (x, _) =>
        {
            InterlockedMax(ref max, Interlocked.Increment(ref current));
            if (x % 3 == 0) await Task.Yield();
            Interlocked.Decrement(ref current);
            return -x;
        }, dop).WaitAsync(Short);

        Assert.Equal(Enumerable.Range(0, 5_000).Select(x => -x), result);
        Assert.InRange(max, 1, dop);
    }

    // ---------------------------------------------------------------- helpers

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while ((current = Volatile.Read(ref target)) < value &&
               Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }

    private sealed class CountingEnumerable(IEnumerable<int> inner) : IEnumerable<int>
    {
        public int GetEnumeratorCalls;
        public bool EnumeratorDisposed;

        public IEnumerator<int> GetEnumerator()
        {
            Interlocked.Increment(ref GetEnumeratorCalls);
            return new Enumerator(inner.GetEnumerator(), this);
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

        private sealed class Enumerator(IEnumerator<int> inner, CountingEnumerable owner) : IEnumerator<int>
        {
            public int Current => inner.Current;
            object System.Collections.IEnumerator.Current => Current;
            public bool MoveNext() => inner.MoveNext();
            public void Reset() => inner.Reset();

            public void Dispose()
            {
                owner.EnumeratorDisposed = true;
                inner.Dispose();
            }
        }
    }
}
