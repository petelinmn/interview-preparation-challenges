using Tasks.InterviewTasks.Task102_CartPricing;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task102_CartPricingServiceTests
{
    private const int TimeoutMs = 10_000;

    private readonly ManualTimeProvider _time = new();

    private sealed class FakeCoupons(Func<string, Task<Coupon?>> handler) : ICouponRepository
    {
        public List<string> Requested { get; } = [];
        public Task<Coupon?> Find(string code) { lock (Requested) Requested.Add(code); return handler(code); }
    }

    private sealed class FakeCustomers(Func<long, Task<CustomerTier>> handler) : ICustomerRepository
    {
        public int Calls;
        public Task<CustomerTier> GetTier(long customerId) { Interlocked.Increment(ref Calls); return handler(customerId); }
    }

    private static FakeCustomers Tier(CustomerTier tier) => new(_ => Task.FromResult(tier));

    private static FakeCoupons NoCoupons() => new(_ => Task.FromResult<Coupon?>(null));

    private FakeCoupons OneCoupon(decimal percent, decimal minSubtotal = 0, TimeSpan? validFor = null)
    {
        var coupon = new Coupon("SALE", percent, minSubtotal, _time.GetUtcNow() + (validFor ?? TimeSpan.FromDays(1)));
        return new(code => Task.FromResult(code == "SALE" ? coupon : null));
    }

    private static readonly IReadOnlyList<CartItem> Cart =
    [
        new("A", 10.00m, 3), // 30
        new("B", 2.50m, 4),  // 10
    ];

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new CartPricingService(null!, Tier(CustomerTier.Regular)));
        Assert.Throws<ArgumentNullException>(() => new CartPricingService(NoCoupons(), null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidItems_Throw_BeforeAnyLookup()
    {
        var customers = Tier(CustomerTier.Gold);
        var service = new CartPricingService(NoCoupons(), customers, _time);

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.CalculateAsync(1, null!, null));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.CalculateAsync(1, [new("A", 1, 0)], null));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.CalculateAsync(1, [new("A", -1, 1)], null));
        Assert.Equal(0, customers.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyCart_IsZero_NoLookups()
    {
        var customers = Tier(CustomerTier.Gold);
        var coupons = OneCoupon(50);

        var result = await new CartPricingService(coupons, customers, _time).CalculateAsync(1, [], "SALE");

        Assert.Equal(new PriceBreakdown(0, 0, 0, null), result);
        Assert.Equal(0, customers.Calls);
        Assert.Empty(coupons.Requested);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(CustomerTier.Regular, 0)]
    [InlineData(CustomerTier.Silver, 2)]
    [InlineData(CustomerTier.Gold, 4)]
    public async Task TierDiscount(CustomerTier tier, int discount)
    {
        decimal expectedDiscount = discount;
        var result = await new CartPricingService(NoCoupons(), Tier(tier), _time).CalculateAsync(1, Cart, null);

        Assert.Equal(new PriceBreakdown(40m, expectedDiscount, 40m - expectedDiscount, null), result);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CouponCode_IsNormalized_AndApplied()
    {
        var coupons = OneCoupon(25);

        var result = await new CartPricingService(coupons, Tier(CustomerTier.Regular), _time)
            .CalculateAsync(1, Cart, "  sale ");

        Assert.Equal(["SALE"], coupons.Requested);
        Assert.Equal(new PriceBreakdown(40m, 10m, 30m, "SALE"), result);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task NoCouponCode_CouponNotSearched(string? code)
    {
        var coupons = OneCoupon(25);

        await new CartPricingService(coupons, Tier(CustomerTier.Regular), _time).CalculateAsync(1, Cart, code);

        Assert.Empty(coupons.Requested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BiggerDiscountWins_TieGoesToCoupon()
    {
        var gold = Tier(CustomerTier.Gold);

        var smallCoupon = await new CartPricingService(OneCoupon(5), gold, _time).CalculateAsync(1, Cart, "SALE");
        Assert.Equal(new PriceBreakdown(40m, 4m, 36m, null), smallCoupon);

        var equalCoupon = await new CartPricingService(OneCoupon(10), gold, _time).CalculateAsync(1, Cart, "SALE");
        Assert.Equal(new PriceBreakdown(40m, 4m, 36m, "SALE"), equalCoupon);

        var bigCoupon = await new CartPricingService(OneCoupon(20), gold, _time).CalculateAsync(1, Cart, "SALE");
        Assert.Equal(new PriceBreakdown(40m, 8m, 32m, "SALE"), bigCoupon);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnknownExpiredOrBelowMinimum_CouponIgnored()
    {
        var silver = Tier(CustomerTier.Silver);
        var expected = new PriceBreakdown(40m, 2m, 38m, null);

        Assert.Equal(expected, await new CartPricingService(OneCoupon(50), silver, _time).CalculateAsync(1, Cart, "OTHER"));
        Assert.Equal(expected, await new CartPricingService(OneCoupon(50, minSubtotal: 40.01m), silver, _time).CalculateAsync(1, Cart, "SALE"));

        var expiring = OneCoupon(50, validFor: TimeSpan.FromHours(1));
        var service = new CartPricingService(expiring, silver, _time);
        Assert.Equal("SALE", (await service.CalculateAsync(1, Cart, "SALE")).AppliedCoupon);
        _time.Advance(TimeSpan.FromHours(1));
        Assert.Equal(expected, await service.CalculateAsync(1, Cart, "SALE"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MinSubtotal_IsInclusive()
    {
        var result = await new CartPricingService(OneCoupon(50, minSubtotal: 40m), Tier(CustomerTier.Regular), _time)
            .CalculateAsync(1, Cart, "SALE");

        Assert.Equal("SALE", result.AppliedCoupon);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Percent_IsClamped_AndRoundedAwayFromZero()
    {
        var huge = await new CartPricingService(OneCoupon(150), Tier(CustomerTier.Regular), _time)
            .CalculateAsync(1, Cart, "SALE");
        Assert.Equal(new PriceBreakdown(40m, 40m, 0m, "SALE"), huge);

        // 0.25 * 10% = 0.025 -> 0.03 (ToEven дал бы 0.02)
        var rounding = await new CartPricingService(NoCoupons(), Tier(CustomerTier.Gold), _time)
            .CalculateAsync(1, [new("X", 0.25m, 1)], null);
        Assert.Equal(new PriceBreakdown(0.25m, 0.03m, 0.22m, null), rounding);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TierAndCoupon_AreLoadedInParallel()
    {
        var tierGate = new TaskCompletionSource<CustomerTier>(TaskCreationOptions.RunContinuationsAsynchronously);
        var couponGate = new TaskCompletionSource<Coupon?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var customers = new FakeCustomers(_ => tierGate.Task);
        var coupons = new FakeCoupons(_ => couponGate.Task);

        var run = new CartPricingService(coupons, customers, _time).CalculateAsync(1, Cart, "SALE");

        await TestWait.Until(() => Volatile.Read(ref customers.Calls) == 1 && coupons.Requested.Count == 1,
            "both lookups should start before either completes");

        couponGate.SetResult(null);
        tierGate.SetResult(CustomerTier.Gold);
        Assert.Equal(new PriceBreakdown(40m, 4m, 36m, null), await run.WaitAsync(TestWait.Short));
    }
}
