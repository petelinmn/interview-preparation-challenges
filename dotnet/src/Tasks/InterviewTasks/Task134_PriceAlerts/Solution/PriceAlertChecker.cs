namespace Tasks.InterviewTasks.Task134_PriceAlerts.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 134. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Объём: миллион подписок нельзя читать целиком — читать пачками.
//   • Что считать «срабатыванием» повторно: после уведомления подписка
//     закрывается (как здесь) или остаётся и ждёт роста цены?
//
// Разбор. Источник цен вызывается один раз на проверку: для 10 000 подписок
// на 500 товаров это один запрос на 500 id, а не 10 000 запросов.
//
// Порядок «уведомить, потом отметить» даёт доставку «хотя бы один раз»:
// если сервис упал между шагами, пользователь получит уведомление повторно,
// но не потеряет его. Обратный порядок потерял бы уведомление. Дубль
// терпимее потери; для строгой защиты от дублей нужен идемпотентный ключ
// в уведомлении.
//
// Сбой одного уведомления не должен блокировать остальных пользователей:
// ловим исключение вокруг NotifyAsync, а подписку оставляем активной.
// Отмену не глотаем: иначе остановка сервиса растянется на весь список.
//
// Что обычно спрашивают дальше:
//   • Как ограничить скорость отправки (rate limit на почтовый шлюз)?
//   • Как параллелить отправку и не потерять порядок отметок?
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
    private readonly IAlertStore _alerts;
    private readonly IPriceSource _prices;
    private readonly IPriceNotifier _notifier;

    public PriceAlertChecker(IAlertStore alerts, IPriceSource prices, IPriceNotifier notifier)
    {
        _alerts = alerts ?? throw new ArgumentNullException(nameof(alerts));
        _prices = prices ?? throw new ArgumentNullException(nameof(prices));
        _notifier = notifier ?? throw new ArgumentNullException(nameof(notifier));
    }

    public async Task<int> CheckAsync(CancellationToken ct = default)
    {
        var active = await _alerts.GetActiveAsync(ct);
        if (active.Count == 0)
            return 0;

        var productIds = active.Select(a => a.ProductId).Distinct().ToList();
        var prices = await _prices.GetPricesAsync(productIds, ct);

        var triggered = 0;
        foreach (var alert in active)
        {
            if (!prices.TryGetValue(alert.ProductId, out var price) || price > alert.TargetPrice)
                continue;

            try
            {
                await _notifier.NotifyAsync(alert.UserId, alert.ProductId, price, ct);
            }
            catch (Exception) when (!ct.IsCancellationRequested)
            {
                continue; // подписка остаётся активной и сработает в следующий раз
            }

            await _alerts.MarkTriggeredAsync(alert.Id, ct);
            triggered++;
        }

        return triggered;
    }
}
