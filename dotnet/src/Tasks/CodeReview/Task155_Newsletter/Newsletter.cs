namespace Tasks.CodeReview.Task155_Newsletter;

// ============================================================================
// Задача 155 (code review): рассылка писем
// ============================================================================
//
// «Иногда отчёт показывает 0 отправленных, хотя письма уходят».
//
// Что должен делать класс:
//   • SendAllAsync отправляет письма всем адресатам и завершается только после
//     того, как закончились все отправки.
//   • Одновременно идёт не больше MaxParallel отправок.
//   • Ошибка по одному адресу не прерывает остальные; адрес попадает в Failed.
//   • Отмена прерывает рассылку исключением OperationCanceledException,
//     а не выглядит как ошибки по адресам.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task155_"
// ============================================================================

public interface IMailer
{
    Task SendAsync(string address, CancellationToken cancellationToken);
}

public sealed record SendReport(int Sent, IReadOnlyList<string> Failed);

public sealed class Newsletter(IMailer mailer)
{
    public const int MaxParallel = 3;

    public Task<SendReport> SendAllAsync(IReadOnlyList<string> addresses, CancellationToken cancellationToken = default)
    {
        var sent = 0;
        var failed = new List<string>();

        addresses.ToList().ForEach(async address =>
        {
            try
            {
                await mailer.SendAsync(address, cancellationToken);
                sent++;
            }
            catch (Exception)
            {
                failed.Add(address);
            }
        });

        return Task.FromResult(new SendReport(sent, failed));
    }
}
