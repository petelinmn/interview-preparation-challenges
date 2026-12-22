using Tasks.Task3_RateLimiter;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task3_TokenBucketRateLimiterTests
{
    private const int TimeoutMs = 10_000;

    private readonly ManualTimeProvider _time = new();

    // 10 токенов в ведре, пополнение 1 токен в секунду
    private TokenBucketRateLimiter Create(int capacity = 10, int tokensPerPeriod = 1, double periodSeconds = 1) =>
        new(capacity, tokensPerPeriod, TimeSpan.FromSeconds(periodSeconds), _time);

    // ------------------------------------------------------------- аргументы

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(-1, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, -5, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(1, 1, -1)]
    public void Ctor_InvalidArguments_Throw(int capacity, int tokensPerPeriod, int periodSeconds)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new TokenBucketRateLimiter(capacity, tokensPerPeriod, TimeSpan.FromSeconds(periodSeconds), _time));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(11)]
    public void TryAcquire_InvalidPermits_Throws(int permits)
    {
        var limiter = Create(capacity: 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => limiter.TryAcquire(permits));
    }

    [Fact]
    public void TryAcquire_InvalidPermits_DoesNotConsumeTokens()
    {
        var limiter = Create(capacity: 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => limiter.TryAcquire(11));

        Assert.Equal(10, limiter.AvailableTokens);
    }

    // -------------------------------------------------------------- базовое

    [Fact]
    public void NewLimiter_IsFull()
    {
        var limiter = Create(capacity: 5);

        Assert.Equal(5, limiter.AvailableTokens);
    }

    [Fact]
    public void Burst_UpToCapacity_IsAllowed_ThenRejected()
    {
        var limiter = Create(capacity: 3);

        Assert.True(limiter.TryAcquire());
        Assert.True(limiter.TryAcquire());
        Assert.True(limiter.TryAcquire());
        Assert.False(limiter.TryAcquire());
        Assert.Equal(0, limiter.AvailableTokens);
    }

    [Fact]
    public void TryAcquire_MultiplePermits()
    {
        var limiter = Create(capacity: 10);

        Assert.True(limiter.TryAcquire(7));
        Assert.Equal(3, limiter.AvailableTokens);
        Assert.True(limiter.TryAcquire(3));
        Assert.Equal(0, limiter.AvailableTokens);
    }

    [Fact]
    public void FailedAcquire_DoesNotConsumeAnything()
    {
        var limiter = Create(capacity: 10);
        Assert.True(limiter.TryAcquire(6));

        Assert.False(limiter.TryAcquire(5));       // нужно 5, есть 4 — отказ целиком

        Assert.Equal(4, limiter.AvailableTokens);
        Assert.True(limiter.TryAcquire(4));
    }

    [Fact]
    public void AvailableTokens_DoesNotConsume()
    {
        var limiter = Create(capacity: 2);

        _ = limiter.AvailableTokens;
        _ = limiter.AvailableTokens;

        Assert.True(limiter.TryAcquire(2));
    }

    // ------------------------------------------------------------- пополнение

    [Fact]
    public void Tokens_AreRefilled_OverTime()
    {
        var limiter = Create(capacity: 10, tokensPerPeriod: 1, periodSeconds: 1);
        Assert.True(limiter.TryAcquire(10));

        _time.Advance(TimeSpan.FromSeconds(3));

        Assert.Equal(3, limiter.AvailableTokens);
        Assert.True(limiter.TryAcquire(3));
        Assert.False(limiter.TryAcquire());
    }

    [Fact]
    public void Refill_IsNotAvailableBeforeFullToken()
    {
        var limiter = Create(capacity: 1, tokensPerPeriod: 1, periodSeconds: 1);
        Assert.True(limiter.TryAcquire());

        _time.Advance(TimeSpan.FromMilliseconds(999));
        Assert.False(limiter.TryAcquire());

        _time.Advance(TimeSpan.FromMilliseconds(1));
        Assert.True(limiter.TryAcquire());
    }

    [Fact]
    public void Refill_IsContinuous_NotOncePerPeriod()
    {
        // 10 токенов за 1 секунду -> 1 токен каждые 100 мс
        var limiter = Create(capacity: 10, tokensPerPeriod: 10, periodSeconds: 1);
        Assert.True(limiter.TryAcquire(10));

        _time.Advance(TimeSpan.FromMilliseconds(500));

        Assert.Equal(5, limiter.AvailableTokens);
    }

    [Fact]
    public void FractionalTokens_AreNotLost_BetweenCalls()
    {
        // 1 токен за 300 мс, проверки каждые 200 мс.
        // Типичная ошибка: при каждом вызове сдвигать "время последнего пополнения"
        // на now, отбрасывая дробную часть, — тогда токен не появится никогда.
        var limiter = Create(capacity: 2, tokensPerPeriod: 1, periodSeconds: 0.3);
        Assert.True(limiter.TryAcquire(2));

        _time.Advance(TimeSpan.FromMilliseconds(200));
        Assert.False(limiter.TryAcquire());          // 0.67 токена

        _time.Advance(TimeSpan.FromMilliseconds(200));
        Assert.True(limiter.TryAcquire());           // 1.33 токена -> один есть, 0.33 остаётся

        _time.Advance(TimeSpan.FromMilliseconds(200));
        Assert.True(limiter.TryAcquire());           // 0.33 + 0.67 = 1.0
    }

    [Fact]
    public void FractionalTokens_AreNotLost_WhenPollingAvailableTokens()
    {
        var limiter = Create(capacity: 1, tokensPerPeriod: 1, periodSeconds: 1);
        Assert.True(limiter.TryAcquire());

        for (var i = 0; i < 9; i++)
        {
            _time.Advance(TimeSpan.FromMilliseconds(100));
            Assert.Equal(0, limiter.AvailableTokens);
        }

        _time.Advance(TimeSpan.FromMilliseconds(100));
        Assert.Equal(1, limiter.AvailableTokens);
    }

    [Fact]
    public void Bucket_DoesNotOverflow_AfterLongIdle()
    {
        var limiter = Create(capacity: 5, tokensPerPeriod: 1, periodSeconds: 1);
        Assert.True(limiter.TryAcquire(5));

        _time.Advance(TimeSpan.FromDays(3650));

        Assert.Equal(5, limiter.AvailableTokens);
        Assert.True(limiter.TryAcquire(5));
        Assert.False(limiter.TryAcquire());
    }

    [Fact]
    public void Bucket_DoesNotOverflow_WhenFullFromStart()
    {
        // Ведро полное с самого начала: простой не должен давать "бонусных" токенов
        var limiter = Create(capacity: 3, tokensPerPeriod: 1, periodSeconds: 1);

        _time.Advance(TimeSpan.FromSeconds(100));

        Assert.True(limiter.TryAcquire(3));
        Assert.False(limiter.TryAcquire());
    }

    [Fact]
    public void SteadyRate_IsRespected_OverLongRun()
    {
        // 5 токенов в секунду, ёмкость 5. Клиент долбит каждые 10 мс в течение 100 секунд.
        // Пропускать должно ровно 5 (начальный запас) + 5 * 100 (пополнение).
        var limiter = Create(capacity: 5, tokensPerPeriod: 5, periodSeconds: 1);
        var allowed = 0;

        for (var i = 0; i < 10_000; i++)
        {
            if (limiter.TryAcquire())
                allowed++;
            _time.Advance(TimeSpan.FromMilliseconds(10));
        }
        if (limiter.TryAcquire())
            allowed++;

        Assert.Equal(5 + 500, allowed);
    }

    [Fact]
    public void DefaultTimeProvider_IsUsedWhenNotSpecified()
    {
        var limiter = new TokenBucketRateLimiter(2, 1, TimeSpan.FromHours(1));

        Assert.True(limiter.TryAcquire());
        Assert.True(limiter.TryAcquire());
        Assert.False(limiter.TryAcquire());
    }

    // ------------------------------------------------------- потокобезопасность

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentAcquire_AllowsExactlyCapacity()
    {
        const int capacity = 100;
        var limiter = Create(capacity: capacity, tokensPerPeriod: 1, periodSeconds: 1);
        var threads = Math.Max(4, Environment.ProcessorCount * 2);
        using var barrier = new Barrier(threads);
        var allowed = 0;

        var workers = Enumerable.Range(0, threads).Select(_ => StartThread(() =>
        {
            barrier.SignalAndWait();
            for (var i = 0; i < 1_000; i++)
                if (limiter.TryAcquire())
                    Interlocked.Increment(ref allowed);
        }));

        await Task.WhenAll(workers);

        Assert.Equal(capacity, allowed);
        Assert.Equal(0, limiter.AvailableTokens);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentAcquire_WithMovingTime_NeverExceedsBudget()
    {
        // Время идёт параллельно с запросами. Пропущено может быть не больше,
        // чем capacity + накоплено за прошедшее время.
        const int capacity = 10;
        var limiter = Create(capacity: capacity, tokensPerPeriod: 1, periodSeconds: 1);
        var threads = Math.Max(4, Environment.ProcessorCount * 2);
        using var barrier = new Barrier(threads + 1);
        var allowed = 0;
        var stop = false;

        var workers = Enumerable.Range(0, threads).Select(_ => StartThread(() =>
        {
            barrier.SignalAndWait();
            while (!Volatile.Read(ref stop))
                if (limiter.TryAcquire(2))
                    Interlocked.Add(ref allowed, 2);
        })).ToArray();

        var clock = StartThread(() =>
        {
            barrier.SignalAndWait();
            for (var i = 0; i < 2_000; i++)
            {
                _time.Advance(TimeSpan.FromMilliseconds(50));
                Thread.SpinWait(200);
            }
            Volatile.Write(ref stop, true);
        });

        await Task.WhenAll([clock, .. workers]);

        // прошло 100 секунд -> максимум 10 + 100 токенов
        Assert.InRange(allowed, 0, capacity + 100);
    }

    // LongRunning = отдельный поток. Barrier блокирует потоки, и в обычном Task.Run
    // тест зависел бы от того, как быстро пул потоков добавит новые.
    private static Task StartThread(Action action) =>
        Task.Factory.StartNew(action, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
}
