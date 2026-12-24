namespace Tasks.InterviewTasks.Task134_PriceAlerts;

// ============================================================================
// Задача 134: уведомления о снижении цены
// ============================================================================
//
// Контекст. Пользователи подписываются на снижение цены: «сообщи, когда
// товар станет дешевле X». Периодическая задача вызывает CheckAsync.
//
// Требования:
//   1. Берём активные подписки (IAlertStore.GetActiveAsync). Если их нет,
//      источник цен не вызываем, возвращаем 0.
//   2. Цены запрашиваем ОДНИМ вызовом GetPricesAsync для всех уникальных
//      товаров (не по вызову на подписку).
//   3. Подписка срабатывает, если цена <= TargetPrice. Если цены на товар
//      нет в ответе — подписку пропускаем.
//   4. Для сработавшей подписки: NotifyAsync, затем MarkTriggeredAsync.
//      Порядок — как в списке подписок, по одной.
//   5. Если NotifyAsync бросил исключение, подписку НЕ отмечаем (она
//      сработает при следующей проверке), остальные обрабатываем дальше,
//      наружу ошибка не выходит. OperationCanceledException из-за ct
//      пробрасывается всегда.
//   6. Исключения GetActiveAsync, GetPricesAsync и MarkTriggeredAsync
//      пробрасываются.
//   7. Возвращаем число подписок, по которым уведомление отправлено
//      и подписка отмечена.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько подписок? Как часто
//      проверка? Повторять ли уведомление, если цена снова упала?)
//   • Почему сначала Notify, потом Mark, а не наоборот? Что произойдёт при
//     падении между ними (at-least-once против at-most-once)?
//   • Почему цены берутся одним запросом?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task134_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Distinct по ProductId, один вызов в источник цен.
//   2. try/catch только вокруг NotifyAsync, с фильтром на отмену.
// ============================================================================

public sealed record PriceAlert(long Id, long UserId, string ProductId, decimal TargetPrice);

public interface IAlertStore
{
    Task<IReadOnlyList<PriceAlert>> GetActiveAsync(CancellationToken ct);
    Task MarkTriggeredAsync(long alertId, CancellationToken ct);
}

public interface IPriceSource
{
    /// <summary>Возвращает цены. Товары без цены в словаре отсутствуют.</summary>
    Task<IReadOnlyDictionary<string, decimal>> GetPricesAsync(
        IReadOnlyCollection<string> productIds, CancellationToken ct);
}

public interface IPriceNotifier
{
    Task NotifyAsync(long userId, string productId, decimal price, CancellationToken ct);
}

public class PriceAlertChecker
{
    public PriceAlertChecker(IAlertStore alerts, IPriceSource prices, IPriceNotifier notifier)
    {
        throw new NotImplementedException();
    }

    public Task<int> CheckAsync(CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
