namespace Tasks.InterviewTasks.Task112_Newsletter.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 112. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько адресов в списке? Тысячи — держим в памяти. Миллионы —
//     нужна потоковая обработка и рассылка через очередь.
//   • Повторять ли упавшую пачку? Почтовый сервис мог принять часть
//     писем, и повтор даст дубли.
//   • Насколько строгой должна быть проверка адреса? Полная проверка
//     по RFC сложна. Простое правило отсеивает очевидный мусор, а настоящую
//     проверку делает почтовый сервис.
//
// Конвейер:
//   нормализация -> отсев мусора -> дедупликация -> отписки -> пачки.
//
// Отписки проверяются одним запросом, а не по запросу на адрес. Список
// на 10 000 адресов — это один сетевой вызов, а не 10 000. Если адресов
// после фильтров не осталось, вызов не нужен вовсе.
//
// Порядок первого появления сохраняется: HashSet отвечает «уже было?»,
// а List хранит порядок. Сам HashSet порядок не гарантирует.
//
// Новый список на пачку. Chunk каждый раз возвращает новый массив.
// Если переиспользовать один буфер и очищать его, а почтовый сервис
// сохранил ссылку (поставил в свою очередь), он увидит пустой или чужой
// список. См. задачу 98.
//
// Ошибка пачки не останавливает рассылку: её адреса уходят в
// FailedRecipients, чтобы их можно было переотправить отдельно. Отмена —
// не ошибка пачки: фильтр when (!cancellationToken.IsCancellationRequested)
// пропускает OperationCanceledException наружу.
//
// Что обычно спрашивают дальше:
//   • Параллельные пачки с лимитом (Parallel.ForEachAsync).
//   • Ограничение скорости почтового сервиса (N писем в секунду).
//   • Идемпотентность: как не отправить второй раз при перезапуске
//     (контрольная точка, см. задачу 106).
// ============================================================================

public interface IUnsubscribeList
{
    /// <summary>Возвращает те адреса из списка, которые отписались. Адреса в нижнем регистре.</summary>
    Task<IReadOnlySet<string>> GetUnsubscribed(IReadOnlyCollection<string> emails, CancellationToken cancellationToken);
}

public interface IMailer
{
    Task SendBatch(IReadOnlyList<string> recipients, string subject, CancellationToken cancellationToken);
}

public sealed record NewsletterReport(
    int Sent,
    int Invalid,
    int Duplicates,
    int Unsubscribed,
    IReadOnlyList<string> FailedRecipients);

public class NewsletterSender
{
    private readonly IUnsubscribeList _unsubscribes;
    private readonly IMailer _mailer;
    private readonly int _batchSize;

    public NewsletterSender(IUnsubscribeList unsubscribes, IMailer mailer, int batchSize = 50)
    {
        ArgumentNullException.ThrowIfNull(unsubscribes);
        ArgumentNullException.ThrowIfNull(mailer);
        ArgumentOutOfRangeException.ThrowIfLessThan(batchSize, 1);

        _unsubscribes = unsubscribes;
        _mailer = mailer;
        _batchSize = batchSize;
    }

    public async Task<NewsletterReport> SendAsync(
        IEnumerable<string?> recipients,
        string subject,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipients);
        if (string.IsNullOrWhiteSpace(subject))
            throw new ArgumentException("Subject is required.", nameof(subject));

        var invalid = 0;
        var duplicates = 0;
        var seen = new HashSet<string>();
        var unique = new List<string>();

        foreach (var raw in recipients)
        {
            var email = raw?.Trim().ToLowerInvariant();
            if (email is null || !IsValid(email))
            {
                invalid++;
                continue;
            }

            if (seen.Add(email))
                unique.Add(email);
            else
                duplicates++;
        }

        if (unique.Count == 0)
            return new NewsletterReport(0, invalid, duplicates, 0, []);

        var unsubscribed = await _unsubscribes.GetUnsubscribed(unique, cancellationToken);
        var toSend = unique.Where(e => !unsubscribed.Contains(e)).ToList();

        var sent = 0;
        var failed = new List<string>();

        foreach (var batch in toSend.Chunk(_batchSize))
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await _mailer.SendBatch(batch, subject, cancellationToken);
                sent += batch.Length;
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // В реальном коде — лог с причиной.
                failed.AddRange(batch);
            }
        }

        return new NewsletterReport(sent, invalid, duplicates, unique.Count - toSend.Count, failed);
    }

    private static bool IsValid(string email)
    {
        var at = email.IndexOf('@');
        return at > 0
            && at == email.LastIndexOf('@')
            && at < email.Length - 1;
    }
}
