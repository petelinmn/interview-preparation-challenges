using WebTasks.Task180_BackgroundJobs;

namespace WebTasks.Tests;

public class Task180_JobWorkerTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Journal
    {
        public readonly System.Collections.Concurrent.ConcurrentQueue<string> Entries = new();
    }

    private sealed class Handler(Journal journal) : IJobHandler, IDisposable
    {
        public Task HandleAsync(int job, CancellationToken cancellationToken)
        {
            journal.Entries.Enqueue($"{(cancellationToken.CanBeCanceled ? "job" : "no-token")}:{job}");
            return job == 1 ? throw new InvalidOperationException() : Task.CompletedTask;
        }

        public void Dispose() => journal.Entries.Enqueue("disposed");
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Scope_на_задание_и_ошибки_не_роняют_сервис()
    {
        var journal = new Journal();
        var queue = new JobQueue();
        await using var app = await TestApp.StartAsync(_ => { }, services => services
            .AddSingleton(journal)
            .AddSingleton(queue)
            .AddScoped<IJobHandler, Handler>()
            .AddHostedService<JobWorker>());

        queue.Channel.Writer.TryWrite(1);
        queue.Channel.Writer.TryWrite(2);
        for (var i = 0; i < 500 && journal.Entries.Count < 4; i++) await Task.Delay(10);
        await app.StopAsync();

        Assert.Equal(["job:1", "disposed", "job:2", "disposed"], journal.Entries);
    }
}
