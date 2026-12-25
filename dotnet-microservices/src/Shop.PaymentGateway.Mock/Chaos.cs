namespace Shop.PaymentGateway.Mock;

/// <summary>Настройки «характера» шлюза. Меняются на лету через PUT /chaos.</summary>
public sealed class ChaosSettings
{
    public int LatencyMs { get; set; }
    public int JitterMs { get; set; }
    /// <summary>Доля запросов, на которые шлюз отвечает 503.</summary>
    public double FailureRate { get; set; }
    /// <summary>Доля запросов, на которые шлюз «зависает» (не отвечает TimeoutMs).</summary>
    public double TimeoutRate { get; set; }
    public int TimeoutMs { get; set; } = 30_000;

    public ChaosSettings Clone() => (ChaosSettings)MemberwiseClone();
}

public enum GatewayOutcome { Approve, Decline, Fail, Hang }

public readonly record struct Decision(TimeSpan Delay, GatewayOutcome Outcome);

public static class ChaosPolicy
{
    /// <summary>Сумма, оканчивающаяся на 666 копеек (n * 1000 + 666), всегда отклоняется: детерминированный отказ для тестов.</summary>
    public static bool IsMagicDecline(long amountCents) => amountCents % 1000 == 666;

    /// <param name="roll">Случайное число [0,1): какая из «неприятностей» случится.</param>
    /// <param name="jitterRoll">Случайное число [0,1) для разброса задержки.</param>
    public static Decision Decide(ChaosSettings s, long amountCents, double roll, double jitterRoll)
    {
        if (roll < s.TimeoutRate)
            return new Decision(TimeSpan.FromMilliseconds(s.TimeoutMs), GatewayOutcome.Hang);

        var delay = TimeSpan.FromMilliseconds(Math.Max(0, s.LatencyMs + (jitterRoll * 2 - 1) * s.JitterMs));
        if (roll < s.TimeoutRate + s.FailureRate)
            return new Decision(delay, GatewayOutcome.Fail);
        return new Decision(delay, IsMagicDecline(amountCents) ? GatewayOutcome.Decline : GatewayOutcome.Approve);
    }
}
