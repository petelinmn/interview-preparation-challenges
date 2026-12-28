using System.Threading.Channels;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace WebTasks.Task180_BackgroundJobs;

// ============================================================================
// Задача 180: BackgroundService и scope
// ============================================================================
//
// JobWorker читает номера заданий из JobQueue и передаёт каждый в IJobHandler.
//   • Обработчик живёт в scope: на каждое задание новый scope, после задания он
//     закрывается.
//   • Исключение обработчика не останавливает сервис (и не валит хост).
//   • Остановка хоста завершает сервис без исключений; токен остановки
//     передаётся в обработчик.
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task180_"
// ============================================================================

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
    protected override Task ExecuteAsync(CancellationToken stoppingToken) => throw new NotImplementedException();
}
