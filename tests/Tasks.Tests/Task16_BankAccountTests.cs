using Tasks.Task16_BankAccount;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task16_BankAccountTests
{
    private const int TimeoutMs = 20_000;
    private const int Threads = 8;

    [Fact]
    public void InvalidArguments_Throw()
    {
        var a = new BankAccount(1, 10);

        Assert.Throws<ArgumentOutOfRangeException>(() => new BankAccount(2, -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => a.Deposit(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => a.TryWithdraw(-1));
        Assert.Throws<ArgumentNullException>(() => BankAccount.Transfer(null!, a, 1));
        Assert.Throws<ArgumentNullException>(() => BankAccount.Transfer(a, null!, 1));
        Assert.Throws<ArgumentException>(() => BankAccount.Transfer(a, a, 1));
    }

    [Fact]
    public void DepositAndWithdraw()
    {
        var account = new BankAccount(1, 100);

        account.Deposit(50);

        Assert.False(account.TryWithdraw(151));
        Assert.True(account.TryWithdraw(150));
        Assert.Equal(0, account.Balance);
        Assert.Equal(1, account.Id);
    }

    [Fact]
    public void Transfer_MovesMoney_OrChangesNothing()
    {
        var a = new BankAccount(1, 100);
        var b = new BankAccount(2);

        Assert.True(BankAccount.Transfer(a, b, 60));
        Assert.False(BankAccount.Transfer(a, b, 60));
        Assert.Equal(40, a.Balance);
        Assert.Equal(60, b.Balance);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentDeposits_NoLostUpdates()
    {
        var account = new BankAccount(1);

        await RunConcurrently(_ =>
        {
            for (var i = 0; i < 50_000; i++)
                account.Deposit(1);
        });

        Assert.Equal(Threads * 50_000, account.Balance);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentWithdrawals_NeverOverdraw()
    {
        var account = new BankAccount(1, 10_000);
        var succeeded = 0;

        await RunConcurrently(_ =>
        {
            for (var i = 0; i < 5_000; i++)
                if (account.TryWithdraw(1))
                    Interlocked.Increment(ref succeeded);
        });

        Assert.Equal(10_000, succeeded);
        Assert.Equal(0, account.Balance);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OppositeTransfers_NoDeadlock_TotalPreserved()
    {
        var a = new BankAccount(1, 1_000);
        var b = new BankAccount(2, 1_000);

        await RunConcurrently(worker =>
        {
            var (from, to) = worker % 2 == 0 ? (a, b) : (b, a);
            for (var i = 0; i < 20_000; i++)
                BankAccount.Transfer(from, to, 1);
        }).WaitAsync(TimeSpan.FromSeconds(15));

        Assert.Equal(2_000, a.Balance + b.Balance);
        Assert.True(a.Balance >= 0 && b.Balance >= 0);
    }

    private static Task RunConcurrently(Action<int> body)
    {
        var barrier = new Barrier(Threads);
        return Task.WhenAll(Enumerable.Range(0, Threads).Select(worker => Task.Factory.StartNew(() =>
        {
            barrier.SignalAndWait(TestWait.Short);
            body(worker);
        }, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)));
    }
}
