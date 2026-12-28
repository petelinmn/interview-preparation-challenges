using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WebTasks.Task180_BackgroundJobs.Solution;

// BackgroundService — singleton, поэтому scoped-сервисы берутся из своего scope.
// Необработанное исключение в ExecuteAsync по умолчанию останавливает хост.
// CreateAsyncScope нужен, если у зависимостей есть IAsyncDisposable.

public sealed class JobQueue
{
    public Channel<int> Channel { get; } = System.Threading.Channels.Channel.CreateUnbounded<int>();
}

public interface IJobHandler
{
    Task HandleAsync(int job, CancellationToken cancellationToken);
}

public sealed class JobWorker(JobQueue queue, IServiceScopeFactory scopes, ILogger<JobWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var job in queue.Channel.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredService<IJobHandler>();
                await handler.HandleAsync(job, stoppingToken);
            }
            catch (Exception exception) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogError(exception, "Задание {Job} не выполнено", job);
            }
        }
    }
}
