using Tasks.InterviewTasks.Task100_Registration;

namespace Tasks.Tests;

public class Task100_RegistrationServiceTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeUsers : IUserRepository
    {
        public List<string> Log { get; } = [];
        public List<User> Added { get; } = [];
        public HashSet<string> Existing { get; init; } = [];
        public Exception? AddError { get; set; }

        public Task<bool> EmailExists(string email)
        {
            Log.Add($"exists:{email}");
            return Task.FromResult(Existing.Contains(email));
        }

        public Task Add(User user)
        {
            Log.Add($"add:{user.Email}");
            if (AddError is not null) return Task.FromException(AddError);
            Added.Add(user);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeHasher : IPasswordHasher
    {
        public string Hash(string password) => $"hash({password})";
    }

    private sealed class FakeEmail(FakeUsers users) : IEmailSender
    {
        public Exception? Error { get; set; }
        public List<string> Sent { get; } = [];

        public Task SendWelcome(string email)
        {
            users.Log.Add($"email:{email}");
            if (Error is not null) return Task.FromException(Error);
            Sent.Add(email);
            return Task.CompletedTask;
        }
    }

    private const string GoodPassword = "secret123";

    private static (RegistrationService Service, FakeUsers Users, FakeEmail Email) Create(FakeUsers? users = null)
    {
        users ??= new FakeUsers();
        var email = new FakeEmail(users);
        return (new RegistrationService(users, new FakeHasher(), email), users, email);
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var users = new FakeUsers();
        Assert.Throws<ArgumentNullException>(() => new RegistrationService(null!, new FakeHasher(), new FakeEmail(users)));
        Assert.Throws<ArgumentNullException>(() => new RegistrationService(users, null!, new FakeEmail(users)));
        Assert.Throws<ArgumentNullException>(() => new RegistrationService(users, new FakeHasher(), null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HappyPath_SavesNormalizedEmailAndHash_ThenSendsEmail()
    {
        var (service, users, email) = Create();

        var status = await service.RegisterAsync("  Ann@Example.COM ", GoodPassword);

        Assert.Equal(RegistrationStatus.Registered, status);
        Assert.Equal([new User("ann@example.com", "hash(secret123)")], users.Added);
        Assert.Equal(["exists:ann@example.com", "add:ann@example.com", "email:ann@example.com"], users.Log);
        Assert.Equal(["ann@example.com"], email.Sent);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("no-at.example.com")]
    [InlineData("@example.com")]
    [InlineData("a@@example.com")]
    [InlineData("a@b@example.com")]
    [InlineData("a@localhost")]
    [InlineData("a@.example.com")]
    [InlineData("a@example.")]
    public async Task InvalidEmail_NoRepositoryCalls(string? input)
    {
        var (service, users, _) = Create();

        Assert.Equal(RegistrationStatus.InvalidEmail, await service.RegisterAsync(input!, GoodPassword));
        Assert.Empty(users.Log);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(null)]
    [InlineData("short1")]
    [InlineData("onlyletters")]
    [InlineData("12345678")]
    public async Task WeakPassword_NoRepositoryCalls(string? password)
    {
        var (service, users, _) = Create();

        Assert.Equal(RegistrationStatus.WeakPassword, await service.RegisterAsync("a@b.com", password!));
        Assert.Empty(users.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidEmail_IsCheckedBeforePassword()
    {
        var (service, _, _) = Create();

        Assert.Equal(RegistrationStatus.InvalidEmail, await service.RegisterAsync("bad", "x"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmailTaken_NothingSaved_NoEmail()
    {
        var (service, users, email) = Create(new FakeUsers { Existing = ["ann@example.com"] });

        Assert.Equal(RegistrationStatus.EmailTaken, await service.RegisterAsync("ANN@example.com", GoodPassword));
        Assert.Empty(users.Added);
        Assert.Empty(email.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RaceOnUniqueIndex_IsEmailTaken_NoEmail()
    {
        var (service, users, email) = Create();
        users.AddError = new DuplicateEmailException();

        Assert.Equal(RegistrationStatus.EmailTaken, await service.RegisterAsync("a@b.com", GoodPassword));
        Assert.Empty(email.Sent);
        Assert.DoesNotContain(users.Log, l => l.StartsWith("email:"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OtherAddFailure_Propagates_NoEmail()
    {
        var (service, users, email) = Create();
        users.AddError = new TimeoutException();

        await Assert.ThrowsAsync<TimeoutException>(() => service.RegisterAsync("a@b.com", GoodPassword));
        Assert.Empty(email.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmailFailure_UserStillRegistered()
    {
        var (service, users, email) = Create();
        email.Error = new HttpRequestException();

        Assert.Equal(RegistrationStatus.RegisteredWithoutEmail, await service.RegisterAsync("a@b.com", GoodPassword));
        Assert.Single(users.Added);
    }
}
