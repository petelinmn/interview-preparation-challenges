namespace Tasks.InterviewTasks.Task101_NotificationFallback;

// ============================================================================
// Задача 101: уведомление с запасными каналами
// ============================================================================
//
// Контекст. Пользователю нужно доставить важное уведомление (например,
// код подтверждения). Есть три канала: push, SMS и email. Каждый может
// не сработать. Пользователь сам выбирает, в каком порядке их пробовать.
//
// Требования:
//   1. Каналы пробуются в порядке предпочтений пользователя, строго по
//      одному. Первый успешный — конец, остальные не вызываются.
//   2. Список предпочтений пуст -> порядок по умолчанию: Push, Sms, Email.
//      Ошибка IUserSettings (в том числе синхронная) -> тоже порядок
//      по умолчанию: уведомление важнее настроек.
//   3. Повторы в предпочтениях пробуются один раз. Канал, для которого
//      нет реализации, пропускается и в FailedChannels не попадает.
//   4. Ошибка канала (в том числе синхронная) -> канал попадает
//      в FailedChannels, пробуется следующий.
//   5. Все каналы упали -> DeliveredVia = null, исключения нет.
//   6. cancellationToken передаётся в канал. Отмена — не ошибка канала:
//      OperationCanceledException пробрасывается, следующие каналы
//      не пробуются. Уже отменённый токен -> каналы не вызываются.
//   7. text null или пустой -> ArgumentException. В конструкторе: null ->
//      ArgumentNullException, два канала одного вида -> ArgumentException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Пробовать каналы по очереди или
//     все сразу? Что, если пользователь получит и SMS, и push?)
//   • Почему здесь нельзя слать во все каналы параллельно?
//   • Как отличить отмену от ошибки канала?
//   • Почему ошибка настроек не должна ронять отправку?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task101"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Словарь Channel -> INotificationChannel в конструкторе.
//   2. Distinct() по списку предпочтений сохраняет первый из повторов.
//   3. catch (Exception) when (!ct.IsCancellationRequested).
// ============================================================================

public enum Channel
{
    Push,
    Sms,
    Email,
}

public interface INotificationChannel
{
    Channel Kind { get; }

    Task Send(long userId, string text, CancellationToken cancellationToken);
}

public interface IUserSettings
{
    Task<IReadOnlyList<Channel>> GetPreferredChannels(long userId);
}

public sealed record DeliveryResult(Channel? DeliveredVia, IReadOnlyList<Channel> FailedChannels);

public class NotificationRouter
{
    public static readonly IReadOnlyList<Channel> DefaultOrder = [Channel.Push, Channel.Sms, Channel.Email];

    public NotificationRouter(IEnumerable<INotificationChannel> channels, IUserSettings settings)
    {
        throw new NotImplementedException();
    }

    public Task<DeliveryResult> NotifyAsync(long userId, string text, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
