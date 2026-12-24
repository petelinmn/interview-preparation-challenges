using Tasks.InterviewTasks.Task133_ShortLinks;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task133_ShortLinkServiceTests
{
    private sealed class FakeStore : ILinkStore
    {
        public readonly Dictionary<string, ShortLink> Links = new();
        public readonly List<string> Clicks = [];
        public int TryAddCalls;
        public Func<string, bool>? ForceTaken;
        public Exception? ClickError;

        public Task<bool> TryAddAsync(ShortLink link, CancellationToken ct)
        {
            TryAddCalls++;
            if (ForceTaken?.Invoke(link.Code) == true || !Links.TryAdd(link.Code, link))
                return Task.FromResult(false);
            return Task.FromResult(true);
        }

        public Task<ShortLink?> GetAsync(string code, CancellationToken ct) =>
            Task.FromResult(Links.GetValueOrDefault(code));

        public Task IncrementClicksAsync(string code, CancellationToken ct)
        {
            if (ClickError is not null) throw ClickError;
            Clicks.Add(code);
            return Task.CompletedTask;
        }
    }

    private sealed class SequenceGenerator(params string[] codes) : ICodeGenerator
    {
        private int _i;
        public int Calls => _i;
        public int LastLength;

        public string Next(int length)
        {
            LastLength = length;
            return codes[Math.Min(_i++, codes.Length - 1)];
        }
    }

    private readonly FakeStore _store = new();
    private readonly ManualTimeProvider _time = new();

    private ShortLinkService Create(params string[] codes) =>
        new(_store, new SequenceGenerator(codes.Length == 0 ? ["abc1234"] : codes), _time);

    [Fact(Timeout = 10_000)]
    public async Task Create_StoresAndReturnsLink()
    {
        var link = await Create("aaaaaaa").CreateAsync("  https://example.com/long/path?x=1  ");

        Assert.Equal("aaaaaaa", link.Code);
        Assert.Equal("https://example.com/long/path?x=1", link.Url);
        Assert.Equal(_time.GetUtcNow(), link.CreatedAt);
        Assert.Null(link.ExpiresAt);
        Assert.Equal(link, _store.Links["aaaaaaa"]);
    }

    [Fact(Timeout = 10_000)]
    public async Task Create_UsesCodeLength()
    {
        var generator = new SequenceGenerator("abcdefg");
        var service = new ShortLinkService(_store, generator, _time);

        await service.CreateAsync("https://example.com");

        Assert.Equal(ShortLinkService.CodeLength, generator.LastLength);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("example.com")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com/file")]
    [InlineData("javascript:alert(1)")]
    public async Task Create_InvalidUrl_Throws(string url)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Create().CreateAsync(url));
        Assert.Equal(0, _store.TryAddCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task Create_NonPositiveTtl_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Create().CreateAsync("https://example.com", TimeSpan.Zero));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => Create().CreateAsync("https://example.com", TimeSpan.FromSeconds(-1)));
    }

    [Fact(Timeout = 10_000)]
    public async Task Create_WithTtl_SetsExpiry()
    {
        var link = await Create().CreateAsync("https://example.com", TimeSpan.FromHours(1));

        Assert.Equal(_time.GetUtcNow().AddHours(1), link.ExpiresAt);
    }

    [Fact(Timeout = 10_000)]
    public async Task Create_RetriesOnCollision()
    {
        _store.ForceTaken = code => code is "taken01" or "taken02";

        var link = await Create("taken01", "taken02", "free003").CreateAsync("https://example.com");

        Assert.Equal("free003", link.Code);
        Assert.Equal(3, _store.TryAddCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task Create_GivesUpAfterMaxAttempts()
    {
        _store.ForceTaken = _ => true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().CreateAsync("https://example.com"));

        Assert.Equal(ShortLinkService.MaxAttempts, _store.TryAddCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task Resolve_ReturnsUrl_AndCountsClick()
    {
        var service = Create("aaaaaaa");
        await service.CreateAsync("https://example.com/x");

        Assert.Equal("https://example.com/x", await service.ResolveAsync("aaaaaaa"));
        Assert.Equal("https://example.com/x", await service.ResolveAsync("aaaaaaa"));

        Assert.Equal(["aaaaaaa", "aaaaaaa"], _store.Clicks);
    }

    [Fact(Timeout = 10_000)]
    public async Task Resolve_Unknown_NullWithoutClick()
    {
        Assert.Null(await Create().ResolveAsync("nothing"));
        Assert.Empty(_store.Clicks);
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Create().ResolveAsync(""));
    }

    [Fact(Timeout = 10_000)]
    public async Task Resolve_Expired_NullWithoutClick()
    {
        var service = Create("aaaaaaa");
        await service.CreateAsync("https://example.com", TimeSpan.FromMinutes(10));

        _time.Advance(TimeSpan.FromMinutes(9));
        Assert.NotNull(await service.ResolveAsync("aaaaaaa"));

        _time.Advance(TimeSpan.FromMinutes(1)); // ровно момент истечения
        Assert.Null(await service.ResolveAsync("aaaaaaa"));
        Assert.Single(_store.Clicks);
    }

    [Fact(Timeout = 10_000)]
    public async Task Resolve_ClickFailure_DoesNotBreakRedirect()
    {
        var service = Create("aaaaaaa");
        await service.CreateAsync("https://example.com/x");
        _store.ClickError = new InvalidOperationException("counter down");

        Assert.Equal("https://example.com/x", await service.ResolveAsync("aaaaaaa"));
    }

    [Fact(Timeout = 10_000)]
    public async Task Resolve_ClickCancellation_Propagates()
    {
        var service = Create("aaaaaaa");
        await service.CreateAsync("https://example.com/x");
        _store.ClickError = new OperationCanceledException();

        await Assert.ThrowsAsync<OperationCanceledException>(() => service.ResolveAsync("aaaaaaa"));
    }
}
