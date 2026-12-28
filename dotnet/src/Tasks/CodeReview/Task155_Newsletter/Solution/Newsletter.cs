using System.Collections.Concurrent;

namespace Tasks.CodeReview.Task155_Newsletter.Solution;

// Замечания к исходному коду:
//   1. List.ForEach с async-лямбдой — это async void: метод не ждёт отправок,
//      а необработанное исключение уронило бы процесс.
//   2. Нет ограничения параллелизма.
//   3. sent++ и List.Add из разных потоков — гонки.
//   4. catch (Exception) проглатывает и отмену.

public interface IMailer
{
    Task SendAsync(string address, CancellationToken cancellationToken);
}

public sealed record SendReport(int Sent, IReadOnlyList<string> Failed);

public sealed class Newsletter(IMailer mailer)
{
    public const int MaxParallel = 3;

    public async Task<SendReport> SendAllAsync(IReadOnlyList<string> addresses, CancellationToken cancellationToken = default)
    {
        var sent = 0;
        var failed = new ConcurrentQueue<string>();
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = MaxParallel,
            CancellationToken = cancellationToken,
        };

        await Parallel.ForEachAsync(addresses, options, async (address, token) =>
        {
            try
            {
                await mailer.SendAsync(address, token);
                Interlocked.Increment(ref sent);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                failed.Enqueue(address);
            }
        });

        return new SendReport(sent, [.. failed]);
    }
}
