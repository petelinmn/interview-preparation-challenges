namespace Tasks.Tests.Infrastructure;

/// <summary>
/// Время, которое двигается только вручную. Поддерживает GetUtcNow и GetTimestamp.
/// (В реальном проекте — FakeTimeProvider из Microsoft.Extensions.TimeProvider.Testing.)
/// </summary>
internal sealed class ManualTimeProvider : TimeProvider
{
    private long _ticks = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero).UtcTicks;

    public override DateTimeOffset GetUtcNow() => new(Interlocked.Read(ref _ticks), TimeSpan.Zero);

    public override long GetTimestamp() => Interlocked.Read(ref _ticks);

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public void Advance(TimeSpan delta) => Interlocked.Add(ref _ticks, delta.Ticks);
}

internal static class TestWait
{
    public static readonly TimeSpan Short = TimeSpan.FromSeconds(5);

    public static async Task Until(Func<bool> condition, string? because = null)
    {
        var deadline = DateTime.UtcNow + Short;
        while (!condition())
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException(because ?? "Condition was not met in time");
            await Task.Delay(5);
        }
    }
}
