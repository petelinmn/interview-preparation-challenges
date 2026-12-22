using Tasks.InterviewTasks.Task126_PromoCode;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task126_PromoServiceTests
{
    private const int TimeoutMs = 10_000;

    /// <summary>Хранилище с честной атомарностью: всё под одним lock.</summary>
    private sealed class FakeStore : IPromoStore
    {
        public readonly Dictionary<string, PromoCode> Codes = new();
        public readonly HashSet<(string, long)> Redemptions = new();
        public readonly List<string> Log = new();
        public bool HasRedeemedLies; // имитирует гонку: проверка уже устарела

        public Task<PromoCode?> Find(string code, CancellationToken cancellationToken)
        {
            lock (Log) Log.Add("find " + code);
            return Task.FromResult(Codes.GetValueOrDefault(code));
        }

        public async Task<bool> HasRedeemed(string code, long userId, CancellationToken cancellationToken)
        {
            await Task.Yield();
            lock (Log)
            {
                Log.Add("has");
                return !HasRedeemedLies && Redemptions.Contains((code, userId));
            }
        }

        public async Task<RedeemOutcome> TryRedeem(string code, long userId, int maxRedemptions, CancellationToken cancellationToken)
        {
            await Task.Yield();
            lock (Log)
            {
                Log.Add($"try {code} {userId} {maxRedemptions}");
                if (Redemptions.Contains((code, userId))) return RedeemOutcome.AlreadyRedeemed;
                if (Redemptions.Count(r => r.Item1 == code) >= maxRedemptions) return RedeemOutcome.LimitReached;
                Redemptions.Add((code, userId));
                return RedeemOutcome.Redeemed;
            }
        }
    }

    private sealed class Env
    {
        public readonly FakeStore Store = new();
        public readonly ManualTimeProvider Time = new();
        public PromoService Service => new(Store, Time);

        public Env(int max = 100, decimal percent = 20, decimal maxDiscount = 500, decimal minTotal = 1000)
        {
            var now = Time.GetUtcNow();
            Store.Codes["SPRING20"] = new PromoCode("SPRING20", percent, maxDiscount, minTotal, max, now - TimeSpan.FromDays(1), now + TimeSpan.FromDays(1));
        }
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new PromoService(null!, new ManualTimeProvider()));
        Assert.Throws<ArgumentNullException>(() => new PromoService(new FakeStore(), null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidatesArguments()
    {
        var env = new Env();
        await Assert.ThrowsAsync<ArgumentException>(() => env.Service.RedeemAsync("  ", 1, 100));
        await Assert.ThrowsAsync<ArgumentException>(() => env.Service.RedeemAsync(null!, 1, 100));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => env.Service.RedeemAsync("SPRING20", 1, 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidCode_Applied_WithDiscount()
    {
        var env = new Env();
        var result = await env.Service.RedeemAsync("SPRING20", 1, 1500);

        Assert.Equal(new PromoResult(PromoStatus.Applied, 300m), result);
        Assert.Contains("try SPRING20 1 100", env.Store.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CodeIsNormalized()
    {
        var env = new Env();
        var result = await env.Service.RedeemAsync("  spring20 ", 1, 1500);

        Assert.Equal(PromoStatus.Applied, result.Status);
        Assert.Equal("find SPRING20", env.Store.Log[0]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Discount_IsCapped()
    {
        var env = new Env();
        var result = await env.Service.RedeemAsync("SPRING20", 1, 10_000);
        Assert.Equal(500m, result.Discount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Discount_RoundsAwayFromZero()
    {
        var env = new Env(percent: 15, minTotal: 0);
        // 0.10 * 15% = 0.015 -> 0.02
        var result = await env.Service.RedeemAsync("SPRING20", 1, 0.10m);
        Assert.Equal(0.02m, result.Discount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnknownCode_NotFound()
    {
        var env = new Env();
        Assert.Equal(new PromoResult(PromoStatus.NotFound, 0m), await env.Service.RedeemAsync("WINTER", 1, 1500));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BeforeStart_NotStarted()
    {
        var env = new Env();
        env.Time.Advance(TimeSpan.FromDays(-2));

        Assert.Equal(PromoStatus.NotStarted, (await env.Service.RedeemAsync("SPRING20", 1, 1500)).Status);
        Assert.DoesNotContain(env.Store.Log, l => l.StartsWith("try"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExactlyAtStart_Works()
    {
        var env = new Env();
        env.Time.Advance(TimeSpan.FromDays(-1));
        Assert.Equal(PromoStatus.Applied, (await env.Service.RedeemAsync("SPRING20", 1, 1500)).Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExactlyAtEnd_Expired()
    {
        var env = new Env();
        env.Time.Advance(TimeSpan.FromDays(1));

        Assert.Equal(PromoStatus.Expired, (await env.Service.RedeemAsync("SPRING20", 1, 1500)).Status);
        Assert.DoesNotContain(env.Store.Log, l => l.StartsWith("try"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SmallOrder_OrderTooSmall_LimitNotSpent()
    {
        var env = new Env();
        Assert.Equal(PromoStatus.OrderTooSmall, (await env.Service.RedeemAsync("SPRING20", 1, 999.99m)).Status);
        Assert.Empty(env.Store.Redemptions);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExactlyMinTotal_Works()
    {
        var env = new Env();
        Assert.Equal(PromoStatus.Applied, (await env.Service.RedeemAsync("SPRING20", 1, 1000)).Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SecondUseBySameUser_AlreadyUsed()
    {
        var env = new Env();
        await env.Service.RedeemAsync("SPRING20", 1, 1500);

        Assert.Equal(new PromoResult(PromoStatus.AlreadyUsed, 0m), await env.Service.RedeemAsync("SPRING20", 1, 1500));
        Assert.Single(env.Store.Redemptions);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RaceDetectedByStore_AlreadyUsed()
    {
        var env = new Env();
        await env.Service.RedeemAsync("SPRING20", 1, 1500);
        env.Store.HasRedeemedLies = true;

        Assert.Equal(PromoStatus.AlreadyUsed, (await env.Service.RedeemAsync("SPRING20", 1, 1500)).Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task LimitReached()
    {
        var env = new Env(max: 2);
        await env.Service.RedeemAsync("SPRING20", 1, 1500);
        await env.Service.RedeemAsync("SPRING20", 2, 1500);

        Assert.Equal(new PromoResult(PromoStatus.LimitReached, 0m), await env.Service.RedeemAsync("SPRING20", 3, 1500));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentRedemptions_RespectLimit()
    {
        var env = new Env(max: 10);
        var service = env.Service;

        var results = await Task.WhenAll(Enumerable.Range(0, 50)
            .Select(i => Task.Run(() => service.RedeemAsync("SPRING20", i, 1500))));

        Assert.Equal(10, results.Count(r => r.Status == PromoStatus.Applied));
        Assert.Equal(40, results.Count(r => r.Status == PromoStatus.LimitReached));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentSameUser_OnlyOneApplied()
    {
        var env = new Env();
        var service = env.Service;

        var results = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(_ => Task.Run(() => service.RedeemAsync("SPRING20", 1, 1500))));

        Assert.Equal(1, results.Count(r => r.Status == PromoStatus.Applied));
        Assert.All(results.Where(r => r.Status != PromoStatus.Applied), r => Assert.Equal(PromoStatus.AlreadyUsed, r.Status));
    }
}
