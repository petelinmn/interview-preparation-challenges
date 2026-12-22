using Tasks.InterviewTasks.Task111_LoginLockout;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task111_LoginThrottleTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeChecker : IPasswordChecker
    {
        public int Calls;
        public readonly List<string> Logins = new();
        public Exception? Error;

        public async Task<bool> Check(string login, string password, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Calls);
            lock (Logins) Logins.Add(login);
            await Task.Yield();
            if (Error is not null) throw Error;
            return password == "right";
        }
    }

    private static (LoginThrottle Throttle, FakeChecker Checker, ManualTimeProvider Time) Create()
    {
        var checker = new FakeChecker();
        var time = new ManualTimeProvider();
        return (new LoginThrottle(checker, time), checker, time);
    }

    private static async Task Fail(LoginThrottle throttle, string login, int times)
    {
        for (var i = 0; i < times; i++)
            Assert.Equal(LoginResult.WrongPassword, await throttle.LoginAsync(login, "wrong"));
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new LoginThrottle(null!, new ManualTimeProvider()));
        Assert.Throws<ArgumentNullException>(() => new LoginThrottle(new FakeChecker(), null!));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData(null)]
    public async Task EmptyLogin_Throws(string? login)
    {
        var (throttle, _, _) = Create();
        await Assert.ThrowsAsync<ArgumentException>(() => throttle.LoginAsync(login!, "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RightPassword_Success()
    {
        var (throttle, checker, _) = Create();
        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
        Assert.Equal(1, checker.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FourFailures_NotLocked()
    {
        var (throttle, _, _) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures - 1);
        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FiveFailures_Locked_CheckerNotCalled_EvenWithRightPassword()
    {
        var (throttle, checker, _) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures);
        var callsBefore = checker.Calls;

        Assert.Equal(LoginResult.Locked, await throttle.LoginAsync("ann", "right"));
        Assert.Equal(LoginResult.Locked, await throttle.LoginAsync("ann", "wrong"));
        Assert.Equal(callsBefore, checker.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Login_IsCaseAndWhitespaceInsensitive()
    {
        var (throttle, checker, _) = Create();
        await throttle.LoginAsync("Ann", "wrong");
        await throttle.LoginAsync(" ANN ", "wrong");
        await throttle.LoginAsync("ann", "wrong");
        await throttle.LoginAsync("aNn", "wrong");
        await throttle.LoginAsync("ann  ", "wrong");

        Assert.Equal(LoginResult.Locked, await throttle.LoginAsync("ann", "right"));
        Assert.All(checker.Logins, l => Assert.Equal("ann", l));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OtherAccounts_NotAffected()
    {
        var (throttle, _, _) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures);
        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("bob", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Lock_ExpiresAfterLockDuration_FromLastFailure()
    {
        var (throttle, _, time) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures);

        time.Advance(LoginThrottle.LockDuration - TimeSpan.FromTicks(1));
        Assert.Equal(LoginResult.Locked, await throttle.LoginAsync("ann", "right"));

        time.Advance(TimeSpan.FromTicks(1));
        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OldFailures_FallOutOfWindow()
    {
        var (throttle, _, time) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures - 1);

        time.Advance(LoginThrottle.Window);
        await Fail(throttle, "ann", 1);

        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailuresInsideWindow_StillCount()
    {
        var (throttle, _, time) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures - 1);

        time.Advance(LoginThrottle.Window - TimeSpan.FromSeconds(1));
        await Fail(throttle, "ann", 1);

        Assert.Equal(LoginResult.Locked, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SlidingWindow_OnlyRecentFailuresCount()
    {
        var (throttle, _, time) = Create();
        // Неудачи в 0, 5, 10, 15, 20 минут: в любом 15-минутном окне их не больше трёх.
        for (var i = 0; i < 5; i++)
        {
            await Fail(throttle, "ann", 1);
            time.Advance(TimeSpan.FromMinutes(5));
        }

        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Success_ResetsFailures()
    {
        var (throttle, _, _) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures - 1);
        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
        await Fail(throttle, "ann", LoginThrottle.MaxFailures - 1);

        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CheckerException_Propagates_AndIsNotAFailure()
    {
        var (throttle, checker, _) = Create();
        await Fail(throttle, "ann", LoginThrottle.MaxFailures - 1);

        checker.Error = new TimeoutException("db");
        await Assert.ThrowsAsync<TimeoutException>(() => throttle.LoginAsync("ann", "wrong"));
        await Assert.ThrowsAsync<TimeoutException>(() => throttle.LoginAsync("ann", "wrong"));
        checker.Error = null;

        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SuccessfulLogins_AreNotTracked()
    {
        var (throttle, _, _) = Create();
        for (var i = 0; i < 50; i++)
            await throttle.LoginAsync("user" + i, "right");

        Assert.Equal(0, throttle.TrackedLogins);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExpiredState_IsCleanedUp()
    {
        var (throttle, _, time) = Create();
        await Fail(throttle, "ann", 2);
        Assert.Equal(1, throttle.TrackedLogins);

        time.Advance(LoginThrottle.Window);
        Assert.Equal(LoginResult.WrongPassword, await throttle.LoginAsync("ann", "wrong"));
        time.Advance(LoginThrottle.Window);
        Assert.Equal(LoginResult.Success, await throttle.LoginAsync("ann", "right"));

        Assert.Equal(0, throttle.TrackedLogins);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentFailures_LockTheAccount()
    {
        var (throttle, _, _) = Create();

        var results = await Task.WhenAll(Enumerable.Range(0, 200)
            .Select(_ => Task.Run(() => throttle.LoginAsync("ann", "wrong"))));

        Assert.All(results, r => Assert.NotEqual(LoginResult.Success, r));
        Assert.Equal(LoginResult.Locked, await throttle.LoginAsync("ann", "right"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentLogins_DifferentUsers_StateStaysConsistent()
    {
        var (throttle, _, _) = Create();

        await Task.WhenAll(Enumerable.Range(0, 100).Select(i => Task.Run(async () =>
        {
            var login = "user" + (i % 10);
            await throttle.LoginAsync(login, "wrong");
            await throttle.LoginAsync(login, "right");
        })));

        // Каждый пользователь сделал 10 неудач, но между ними были успешные входы,
        // поэтому точный итог зависит от порядка. Главное — ничего не сломалось.
        Assert.InRange(throttle.TrackedLogins, 0, 10);
    }
}
