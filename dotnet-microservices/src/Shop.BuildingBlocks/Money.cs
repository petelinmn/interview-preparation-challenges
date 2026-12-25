namespace Shop.BuildingBlocks;

/// <summary>Деньги храним целыми копейками; наружу в REST отдаём decimal.</summary>
public static class Money
{
    public static long ToCents(decimal amount)
    {
        var cents = amount * 100m;
        if (cents != decimal.Truncate(cents))
            throw new ArgumentException($"У суммы {amount} больше двух знаков после запятой", nameof(amount));
        return checked((long)cents);
    }

    public static decimal FromCents(long cents) => cents / 100m;
}
