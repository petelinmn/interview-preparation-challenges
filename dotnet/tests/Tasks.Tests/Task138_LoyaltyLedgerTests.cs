using Tasks.InterviewTasks.Task138_LoyaltyPoints;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task138_LoyaltyLedgerTests
{
    private readonly ManualTimeProvider _time = new();

    private LoyaltyLedger Create() => new(_time);

    private static readonly TimeSpan Year = TimeSpan.FromDays(LoyaltyLedger.LifetimeDays);

    [Fact]
    public void Validation()
    {
        var ledger = Create();

        Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Earn(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ledger.Earn(1, -5));
        Assert.Throws<ArgumentOutOfRangeException>(() => ledger.TrySpend(1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => ledger.ExpiringWithin(1, TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void UnknownUser_ZeroBalance_CannotSpend()
    {
        var ledger = Create();

        Assert.Equal(0, ledger.Balance(42));
        Assert.False(ledger.TrySpend(42, 1));
        Assert.Equal(0, ledger.ExpiringWithin(42, Year));
        Assert.Equal(0, ledger.TrackedUsers);
    }

    [Fact]
    public void Earn_SumsBalance_PerUser()
    {
        var ledger = Create();
        ledger.Earn(1, 100);
        ledger.Earn(1, 50);
        ledger.Earn(2, 7);

        Assert.Equal(150, ledger.Balance(1));
        Assert.Equal(7, ledger.Balance(2));
    }

    [Fact]
    public void TrySpend_Success_ReducesBalance()
    {
        var ledger = Create();
        ledger.Earn(1, 100);

        Assert.True(ledger.TrySpend(1, 30));
        Assert.Equal(70, ledger.Balance(1));
        Assert.True(ledger.TrySpend(1, 70));
        Assert.Equal(0, ledger.Balance(1));
        Assert.Equal(0, ledger.TrackedUsers);
    }

    [Fact]
    public void TrySpend_NotEnough_ChangesNothing()
    {
        var ledger = Create();
        ledger.Earn(1, 40);
        ledger.Earn(1, 40);

        Assert.False(ledger.TrySpend(1, 81));
        Assert.Equal(80, ledger.Balance(1));
    }

    [Fact]
    public void Points_ExpireExactlyAfterLifetime()
    {
        var ledger = Create();
        ledger.Earn(1, 100);

        _time.Advance(Year - TimeSpan.FromTicks(1));
        Assert.Equal(100, ledger.Balance(1));

        _time.Advance(TimeSpan.FromTicks(1));
        Assert.Equal(0, ledger.Balance(1));
        Assert.False(ledger.TrySpend(1, 1));
    }

    [Fact]
    public void Spend_TakesOldestLotsFirst()
    {
        var ledger = Create();
        ledger.Earn(1, 100);                       // сгорит в день 365
        _time.Advance(TimeSpan.FromDays(100));
        ledger.Earn(1, 100);                       // сгорит в день 465

        Assert.True(ledger.TrySpend(1, 150));      // 100 из первой + 50 из второй

        _time.Advance(TimeSpan.FromDays(265));     // день 365: первая партия мертва
        Assert.Equal(50, ledger.Balance(1));       // осталось только 50 из второй
    }

    [Fact]
    public void Spend_DoesNotUseExpiredLots()
    {
        var ledger = Create();
        ledger.Earn(1, 100);
        _time.Advance(TimeSpan.FromDays(200));
        ledger.Earn(1, 30);
        _time.Advance(TimeSpan.FromDays(170)); // первая партия уже сгорела

        Assert.False(ledger.TrySpend(1, 31));
        Assert.True(ledger.TrySpend(1, 30));
    }

    [Fact]
    public void ExpiringWithin_CountsLotsUpToBoundary()
    {
        var ledger = Create();
        ledger.Earn(1, 100);                       // сгорит в день 365
        _time.Advance(TimeSpan.FromDays(100));
        ledger.Earn(1, 10);                        // сгорит в день 465
        _time.Advance(TimeSpan.FromDays(200));     // сейчас день 300

        Assert.Equal(0, ledger.ExpiringWithin(1, TimeSpan.FromDays(64)));
        Assert.Equal(100, ledger.ExpiringWithin(1, TimeSpan.FromDays(65)));   // граница включительно
        Assert.Equal(100, ledger.ExpiringWithin(1, TimeSpan.FromDays(164)));
        Assert.Equal(110, ledger.ExpiringWithin(1, TimeSpan.FromDays(165)));
        Assert.Equal(0, ledger.ExpiringWithin(1, TimeSpan.Zero));
    }

    [Fact]
    public void DeadLotsAreRemoved_UserNoLongerTracked()
    {
        var ledger = Create();
        ledger.Earn(1, 10);
        ledger.Earn(2, 10);
        Assert.Equal(2, ledger.TrackedUsers);

        _time.Advance(Year);
        ledger.Balance(1);

        Assert.Equal(1, ledger.TrackedUsers);
        ledger.Earn(2, 5); // пользователь 2: мёртвая партия выброшена, новая — живая
        Assert.Equal(5, ledger.Balance(2));
    }

    [Fact(Timeout = 20_000)]
    public async Task ConcurrentSpend_NeverOverspends()
    {
        var ledger = Create();
        ledger.Earn(1, 1000);
        var succeeded = 0;

        await Task.WhenAll(Enumerable.Range(0, 32).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 50; i++)
                if (ledger.TrySpend(1, 7))
                    Interlocked.Increment(ref succeeded);
        })));

        Assert.Equal(142, succeeded);               // 1000 / 7 = 142 остаток 6
        Assert.Equal(1000 - 142 * 7, ledger.Balance(1));
    }

    [Fact(Timeout = 20_000)]
    public async Task ConcurrentEarn_LosesNothing()
    {
        var ledger = Create();

        await Task.WhenAll(Enumerable.Range(0, 16).Select(_ => Task.Run(() =>
        {
            for (var i = 0; i < 500; i++)
                ledger.Earn(1, 1);
        })));

        Assert.Equal(8000, ledger.Balance(1));
    }
}
