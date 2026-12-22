namespace Tasks.InterviewTasks.Task112_Newsletter;

// ============================================================================
// Задача 112: рассылка по списку адресов
// ============================================================================
//
// Контекст. Маркетинг загружает список адресов (выгрузка из CRM, в ней
// мусор, дубли и разный регистр) и тему письма. Нужно разослать письмо
// всем, кто не отписался. Почтовый сервис принимает письмо сразу на пачку
// получателей.
//
// Требования:
//   1. SendAsync(recipients, subject) возвращает NewsletterReport.
//      subject пустой -> ArgumentException, recipients null ->
//      ArgumentNullException.
//   2. Адрес нормализуется: Trim и нижний регистр. Корректный адрес —
//      ровно один '@', и он не первый и не последний символ. Остальные
//      (в том числе null и пустые) считаются в Invalid и не отправляются.
//   3. Повтор адреса после нормализации считается в Duplicates.
//      Письмо уходит один раз.
//   4. Отписавшиеся узнаются одним вызовом IUnsubscribeList.GetUnsubscribed
//      со всеми уникальными корректными адресами. Если таких адресов нет,
//      метод не вызывается. Отписавшиеся считаются в Unsubscribed.
//   5. Остальные отправляются пачками по batchSize, в порядке первого
//      появления в списке. Пачки идут по очереди. Каждой пачке — свой
//      новый список (почтовый сервис может хранить ссылку).
//   6. Если пачка упала (любое исключение, кроме отмены), её адреса
//      попадают в FailedRecipients, рассылка продолжается со следующей.
//      Sent — сколько адресов ушло успешно.
//   7. Отмена -> OperationCanceledException.
//   8. batchSize < 1 -> ArgumentOutOfRangeException, зависимость null ->
//      ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько адресов бывает? Можно ли
//     повторить упавшую пачку? Что, если адресов миллион?)
//   • Почему отписку проверяем одним вызовом, а не по адресу?
//   • Зачем отправлять новый список на каждую пачку?
//   • Как отличить отмену от ошибки почтового сервиса?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task112"
//
// Подсказки, если застрянешь (читай по одной):
//   1. HashSet<string> seen для дублей и List<string> для порядка.
//   2. Enumerable.Chunk(batchSize) возвращает новый массив на каждую пачку.
//   3. catch (Exception) when (!cancellationToken.IsCancellationRequested).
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
    public NewsletterSender(IUnsubscribeList unsubscribes, IMailer mailer, int batchSize = 50)
    {
        throw new NotImplementedException();
    }

    public Task<NewsletterReport> SendAsync(
        IEnumerable<string?> recipients,
        string subject,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
