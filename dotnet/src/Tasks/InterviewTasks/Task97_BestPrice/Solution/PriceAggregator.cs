namespace Tasks.InterviewTasks.Task97_BestPrice.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 97. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Что важнее: самая низкая цена или быстрый ответ? (Здесь — лучшая
//     цена среди тех, кто успел.)
//   • Таймаут общий или на каждого поставщика? Одинаковый для всех?
//   • Что показать, если не ответил никто: ошибку или «цена недоступна»?
//   • Нужен ли кэш цен? Нужен ли повтор при ошибке?
//
// Почему не Task.WhenAny. WhenAny вернул бы самого быстрого, а нужен
// самый дешёвый среди всех, кто уложился в таймаут. Поэтому ждём всех
// через WhenAll, но каждый ограничен своим таймаутом.
//
// Таймаут и отмена — разные вещи:
//   • Таймаут поставщика — его личная проблема: ответ игнорируется,
//     остальные продолжают. Пользователь получит цену от тех, кто успел.
//   • Отмена пользователем — общая: результат никому не нужен, значит
//     бросаем OperationCanceledException, а не делаем вид, что цен нет.
// Различаем их фильтром: catch (...) when (!cancellationToken.IsCancellationRequested).
//
// Связанный токен на каждого поставщика: CreateLinkedTokenSource(внешний)
// + CancelAfter(таймаут). Поставщик получает один токен, который
// отменится либо по таймауту, либо по отмене пользователя.
// `using` освобождает источник и его таймер.
//
// WaitAsync(token) нужен для поставщика, который не смотрит на токен.
// Без него метод ждал бы его вечно, даже после таймаута. Сама задача
// поставщика продолжит работу в фоне; её исключение мы не ждём, но и не
// рискуем: WaitAsync уже «подписан» на неё.
//
// Метод AskAsync объявлен async, поэтому синхронное исключение из
// GetPrice тоже попадает в catch.
//
// Победитель при равных ценах — раньше в списке: результаты WhenAll идут
// в порядке задач, а сравнение строгое (<).
//
// Что обычно спрашивают дальше:
//   • «Не ждать всех: если за 200 мс ответили трое, отдать лучшую из них».
//     Общий дедлайн вместо таймаута на каждого.
//   • Hedging: дублировать запрос к медленному поставщику.
//   • Circuit breaker для поставщика, который постоянно падает (задача 19).
// ============================================================================

public interface IPriceProvider
{
    string Name { get; }

    Task<decimal?> GetPrice(string sku, CancellationToken cancellationToken);
}

public sealed record BestPrice(string Provider, decimal Price);

public class PriceAggregator
{
    private readonly IReadOnlyList<IPriceProvider> _providers;
    private readonly TimeSpan _perProviderTimeout;

    public PriceAggregator(IReadOnlyList<IPriceProvider> providers, TimeSpan perProviderTimeout)
    {
        ArgumentNullException.ThrowIfNull(providers);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(perProviderTimeout, TimeSpan.Zero);

        _providers = providers.ToArray(); // защитная копия
        _perProviderTimeout = perProviderTimeout;
    }

    public async Task<BestPrice?> GetBestPriceAsync(string sku, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        cancellationToken.ThrowIfCancellationRequested();

        var tasks = _providers.Select(p => AskAsync(p, sku, cancellationToken)).ToArray();
        var prices = await Task.WhenAll(tasks);

        cancellationToken.ThrowIfCancellationRequested();

        BestPrice? best = null;
        for (var i = 0; i < prices.Length; i++)
        {
            if (prices[i] is { } price && (best is null || price < best.Price))
                best = new BestPrice(_providers[i].Name, price);
        }

        return best;
    }

    private async Task<decimal?> AskAsync(IPriceProvider provider, string sku, CancellationToken cancellationToken)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        cts.CancelAfter(_perProviderTimeout);

        try
        {
            var price = await provider.GetPrice(sku, cts.Token).WaitAsync(cts.Token);
            return price > 0 ? price : null;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // Таймаут или ошибка поставщика. В реальном коде здесь лог/метрика.
            return null;
        }
    }
}
