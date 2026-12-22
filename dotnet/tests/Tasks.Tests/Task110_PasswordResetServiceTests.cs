using Tasks.InterviewTasks.Task110_PasswordReset;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task110_PasswordResetServiceTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeUsers : IUserDirectory
    {
        public readonly Dictionary<string, UserAccount> ByEmail = new();
        public readonly List<(long UserId, string Password)> PasswordChanges = new();
        public readonly List<string> Lookups = new();
        public Exception? SetPasswordError;

        public Task<UserAccount?> FindByEmail(string normalizedEmail, CancellationToken cancellationToken)
        {
            lock (Lookups) Lookups.Add(normalizedEmail);
            return Task.FromResult(ByEmail.GetValueOrDefault(normalizedEmail));
        }

        public Task SetPassword(long userId, string newPassword, CancellationToken cancellationToken)
        {
            if (SetPasswordError is not null) return Task.FromException(SetPasswordError);
            lock (PasswordChanges) PasswordChanges.Add((userId, newPassword));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeTokens : IResetTokenStore
    {
        public readonly Dictionary<string, ResetToken> Tokens = new();
        public readonly HashSet<string> Used = new();
        public readonly List<string> Events;

        public FakeTokens(List<string> events) => Events = events;

        public Task Save(ResetToken token, CancellationToken cancellationToken)
        {
            lock (Tokens) { Tokens[token.Value] = token; Events.Add("save"); }
            return Task.CompletedTask;
        }

        public Task<ResetToken?> Find(string token, CancellationToken cancellationToken)
        {
            lock (Tokens) return Task.FromResult(Tokens.GetValueOrDefault(token));
        }

        public async Task<bool> TryConsume(string token, CancellationToken cancellationToken)
        {
            await Task.Yield();
            lock (Tokens) { Events.Add("consume"); return Used.Add(token); }
        }
    }

    private sealed class FakeEmail : IResetEmailSender
    {
        public readonly List<(string Email, string Token)> Sent = new();
        public readonly List<string> Events;
        public Exception? Error;

        public FakeEmail(List<string> events) => Events = events;

        public Task Send(string email, string token, CancellationToken cancellationToken)
        {
            if (Error is not null) return Task.FromException(Error);
            lock (Sent) { Sent.Add((email, token)); Events.Add("send"); }
            return Task.CompletedTask;
        }
    }

    private sealed class SequenceGenerator : ITokenGenerator
    {
        private int _n;
        public string NewToken() => "tok" + Interlocked.Increment(ref _n);
    }

    private sealed class Env
    {
        public readonly List<string> Events = new();
        public readonly FakeUsers Users = new();
        public readonly FakeTokens Tokens;
        public readonly FakeEmail Email;
        public readonly ManualTimeProvider Time = new();
        public readonly PasswordResetService Service;

        public Env()
        {
            Tokens = new FakeTokens(Events);
            Email = new FakeEmail(Events);
            Users.ByEmail["ann@example.com"] = new UserAccount(1, "ann@example.com");
            Service = new PasswordResetService(Users, Tokens, Email, new SequenceGenerator(), Time);
        }

        public void AddToken(string value, long userId, TimeSpan validFor) =>
            Tokens.Tokens[value] = new ResetToken(value, userId, Time.GetUtcNow() + validFor);
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var events = new List<string>();
        var u = new FakeUsers();
        var t = new FakeTokens(events);
        var e = new FakeEmail(events);
        var g = new SequenceGenerator();
        var time = new ManualTimeProvider();

        Assert.Throws<ArgumentNullException>(() => new PasswordResetService(null!, t, e, g, time));
        Assert.Throws<ArgumentNullException>(() => new PasswordResetService(u, null!, e, g, time));
        Assert.Throws<ArgumentNullException>(() => new PasswordResetService(u, t, null!, g, time));
        Assert.Throws<ArgumentNullException>(() => new PasswordResetService(u, t, e, null!, time));
        Assert.Throws<ArgumentNullException>(() => new PasswordResetService(u, t, e, g, null!));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Request_EmptyEmail_Throws(string? email)
    {
        var env = new Env();
        await Assert.ThrowsAsync<ArgumentException>(() => env.Service.RequestResetAsync(email!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Request_NormalizesEmail()
    {
        var env = new Env();
        await env.Service.RequestResetAsync("  Ann@Example.COM ");
        Assert.Equal(["ann@example.com"], env.Users.Lookups);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Request_UnknownEmail_SilentlyDoesNothing()
    {
        var env = new Env();
        await env.Service.RequestResetAsync("nobody@example.com");
        Assert.Empty(env.Tokens.Tokens);
        Assert.Empty(env.Email.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Request_KnownUser_SavesTokenWithExpiry_ThenSendsIt()
    {
        var env = new Env();
        var now = env.Time.GetUtcNow();

        await env.Service.RequestResetAsync("ann@example.com");

        var token = Assert.Single(env.Tokens.Tokens.Values);
        Assert.Equal(1, token.UserId);
        Assert.Equal(now + PasswordResetService.TokenLifetime, token.ExpiresAt);
        Assert.Equal([("ann@example.com", token.Value)], env.Email.Sent);
        Assert.Equal(["save", "send"], env.Events);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Request_EmailFailure_Propagates()
    {
        var env = new Env();
        env.Email.Error = new TimeoutException("smtp");
        await Assert.ThrowsAsync<TimeoutException>(() => env.Service.RequestResetAsync("ann@example.com"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_ValidToken_ChangesPassword()
    {
        var env = new Env();
        env.AddToken("t1", 1, TimeSpan.FromMinutes(10));

        var result = await env.Service.ResetAsync("t1", "new-password");

        Assert.Equal(ResetResult.Success, result);
        Assert.Equal([(1L, "new-password")], env.Users.PasswordChanges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_WeakPassword_DoesNotConsumeToken()
    {
        var env = new Env();
        env.AddToken("t1", 1, TimeSpan.FromMinutes(10));

        Assert.Equal(ResetResult.WeakPassword, await env.Service.ResetAsync("t1", "short"));
        Assert.Empty(env.Tokens.Used);
        Assert.Empty(env.Users.PasswordChanges);

        Assert.Equal(ResetResult.Success, await env.Service.ResetAsync("t1", "long-enough"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_UnknownToken_Invalid()
    {
        var env = new Env();
        Assert.Equal(ResetResult.InvalidToken, await env.Service.ResetAsync("nope", "new-password"));
        Assert.Empty(env.Users.PasswordChanges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_ExactlyAtExpiry_Expired()
    {
        var env = new Env();
        env.AddToken("t1", 1, TimeSpan.FromMinutes(10));
        env.Time.Advance(TimeSpan.FromMinutes(10));

        Assert.Equal(ResetResult.Expired, await env.Service.ResetAsync("t1", "new-password"));
        Assert.Empty(env.Tokens.Used);
        Assert.Empty(env.Users.PasswordChanges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_JustBeforeExpiry_Works()
    {
        var env = new Env();
        env.AddToken("t1", 1, TimeSpan.FromMinutes(10));
        env.Time.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromTicks(1));

        Assert.Equal(ResetResult.Success, await env.Service.ResetAsync("t1", "new-password"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_TokenUsedTwice_SecondIsInvalid()
    {
        var env = new Env();
        env.AddToken("t1", 1, TimeSpan.FromMinutes(10));

        Assert.Equal(ResetResult.Success, await env.Service.ResetAsync("t1", "new-password"));
        Assert.Equal(ResetResult.InvalidToken, await env.Service.ResetAsync("t1", "other-password"));
        Assert.Single(env.Users.PasswordChanges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_ConcurrentSameToken_OnlyOneSucceeds()
    {
        var env = new Env();
        env.AddToken("t1", 1, TimeSpan.FromMinutes(10));

        var results = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(i => Task.Run(() => env.Service.ResetAsync("t1", "password-" + i))));

        Assert.Equal(1, results.Count(r => r == ResetResult.Success));
        Assert.Equal(19, results.Count(r => r == ResetResult.InvalidToken));
        Assert.Single(env.Users.PasswordChanges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reset_TokenConsumedBeforePasswordChange()
    {
        var env = new Env();
        env.AddToken("t1", 1, TimeSpan.FromMinutes(10));
        env.Users.SetPasswordError = new InvalidOperationException("db");

        await Assert.ThrowsAsync<InvalidOperationException>(() => env.Service.ResetAsync("t1", "new-password"));
        Assert.Contains("t1", env.Tokens.Used);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FullFlow_RequestThenReset()
    {
        var env = new Env();
        await env.Service.RequestResetAsync("ann@example.com");
        var token = env.Email.Sent.Single().Token;

        Assert.Equal(ResetResult.Success, await env.Service.ResetAsync(token, "brand-new-pass"));
        Assert.Equal([(1L, "brand-new-pass")], env.Users.PasswordChanges);
    }
}
