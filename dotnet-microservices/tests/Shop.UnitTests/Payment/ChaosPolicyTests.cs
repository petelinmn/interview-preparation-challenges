using Shop.PaymentGateway.Mock;

namespace Shop.UnitTests.Payment;

public class ChaosPolicyTests
{
    private static ChaosSettings S(int latency = 0, int jitter = 0, double fail = 0, double timeout = 0) =>
        new() { LatencyMs = latency, JitterMs = jitter, FailureRate = fail, TimeoutRate = timeout, TimeoutMs = 9999 };

    [Fact]
    public void Calm_Approves_AfterLatency()
    {
        var d = ChaosPolicy.Decide(S(latency: 80), 1000, roll: 0.5, jitterRoll: 0.5);
        Assert.Equal(GatewayOutcome.Approve, d.Outcome);
        Assert.Equal(TimeSpan.FromMilliseconds(80), d.Delay);
    }

    [Theory]
    [InlineData(0.0, 60)]    // минимальный разброс: 100 - 40
    [InlineData(1.0, 140)]   // максимальный: 100 + 40
    public void Jitter_StaysWithinBounds(double jitterRoll, int expectedMs)
    {
        var d = ChaosPolicy.Decide(S(latency: 100, jitter: 40), 1000, 0.9, jitterRoll);
        Assert.Equal(expectedMs, d.Delay.TotalMilliseconds, 0.001);
    }

    [Fact]
    public void NegativeDelay_IsClampedToZero()
    {
        var d = ChaosPolicy.Decide(S(latency: 10, jitter: 100), 1000, 0.9, 0.0);
        Assert.Equal(TimeSpan.Zero, d.Delay);
    }

    [Fact]
    public void SmallRoll_HangsFirst_WithTimeoutDelay()
    {
        var d = ChaosPolicy.Decide(S(fail: 0.5, timeout: 0.1), 1000, roll: 0.05, jitterRoll: 0.5);
        Assert.Equal(GatewayOutcome.Hang, d.Outcome);
        Assert.Equal(TimeSpan.FromMilliseconds(9999), d.Delay);
    }

    [Fact]
    public void RollInFailureBand_Fails()
    {
        var d = ChaosPolicy.Decide(S(fail: 0.5, timeout: 0.1), 1000, roll: 0.3, jitterRoll: 0.5);
        Assert.Equal(GatewayOutcome.Fail, d.Outcome);
    }

    [Fact]
    public void RollAboveBands_Approves()
    {
        var d = ChaosPolicy.Decide(S(fail: 0.5, timeout: 0.1), 1000, roll: 0.7, jitterRoll: 0.5);
        Assert.Equal(GatewayOutcome.Approve, d.Outcome);
    }

    [Theory]
    [InlineData(666, true)]
    [InlineData(1666, true)]
    [InlineData(66_666, true)]
    [InlineData(667, false)]
    [InlineData(0, false)]
    public void MagicAmounts_AreDeclined(long cents, bool declined)
    {
        var d = ChaosPolicy.Decide(S(), cents, 0.9, 0.5);
        Assert.Equal(declined ? GatewayOutcome.Decline : GatewayOutcome.Approve, d.Outcome);
    }

    [Fact]
    public void Distribution_MatchesConfiguredRates()
    {
        var rnd = new Random(1);
        var settings = S(fail: 0.2, timeout: 0.1);
        var results = Enumerable.Range(0, 20_000)
            .Select(_ => ChaosPolicy.Decide(settings, 1000, rnd.NextDouble(), rnd.NextDouble()).Outcome).ToList();

        Assert.InRange(results.Count(r => r == GatewayOutcome.Hang) / 20_000.0, 0.09, 0.11);
        Assert.InRange(results.Count(r => r == GatewayOutcome.Fail) / 20_000.0, 0.19, 0.21);
    }
}
