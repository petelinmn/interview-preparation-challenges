using Tasks.CodeReview.Task155_Newsletter;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task155_NewsletterTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Mailer : IMailer
    {
        private readonly TaskCompletionSource _gate = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _started;

        public int Started => Volatile.Read(ref _started);

        public void Release() => _gate.TrySetResult();

        public async Task SendAsync(string address, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref _started);
            await _gate.Task.WaitAsync(cancellationToken);
            if (address.StartsWith("bad")) throw new InvalidOperationException(address);
        }
    }

    private static readonly string[] Many = ["a", "b", "c", "d", "e", "f", "g"];

    [Fact(Timeout = TimeoutMs)]
    public async Task Ждёт_окончания_всех_отправок()
    {
        var mailer = new Mailer();
        var task = new Newsletter(mailer).SendAllAsync(["a", "bad", "c"]);
        await TestWait.Until(() => mailer.Started == 3);
        Assert.False(task.IsCompleted);

        mailer.Release();
        var report = await task;

        Assert.Equal(2, report.Sent);
        Assert.Equal(["bad"], report.Failed);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Ограничивает_параллелизм()
    {
        var mailer = new Mailer();
        var task = new Newsletter(mailer).SendAllAsync(Many);
        await TestWait.Until(() => mailer.Started >= Newsletter.MaxParallel);
        await Task.Delay(50);

        Assert.Equal(Newsletter.MaxParallel, mailer.Started);

        mailer.Release();
        Assert.Equal(Many.Length, (await task).Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Отмена_не_считается_ошибкой_адреса()
    {
        var mailer = new Mailer();
        using var cts = new CancellationTokenSource();
        var task = new Newsletter(mailer).SendAllAsync(Many, cts.Token);
        await TestWait.Until(() => mailer.Started > 0);

        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }
}
