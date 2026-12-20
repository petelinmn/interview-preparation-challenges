namespace Tasks.Tests.Infrastructure;

/// <summary>
/// Замена Task.Delay для тестов: пауза заканчивается, только когда тест вызовет Fire.
/// </summary>
internal sealed class ManualDelay
{
    private readonly List<(TimeSpan Duration, TaskCompletionSource Source)> _calls = [];

    public int Count
    {
        get { lock (_calls) return _calls.Count; }
    }

    public Task Delay(TimeSpan duration, CancellationToken cancellationToken)
    {
        var source = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        cancellationToken.Register(() => source.TrySetCanceled(cancellationToken));
        lock (_calls) _calls.Add((duration, source));
        return source.Task;
    }

    public TimeSpan Duration(int index)
    {
        lock (_calls) return _calls[index].Duration;
    }

    public void Fire(int index)
    {
        lock (_calls) _calls[index].Source.TrySetResult();
    }
}
