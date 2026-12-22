namespace Tasks.InterviewTasks.Task97_BestPrice;

// ============================================================================
// Задача 97: лучшая цена от нескольких поставщиков
// ============================================================================
//
// Контекст. Маркетплейс показывает лучшую цену на товар. Цены дают внешние
// поставщики. Одни отвечают быстро, другие медленно, третьи иногда падают.
// Пользователь не должен ждать самого медленного поставщика.
//
// Требования:
//   1. Все поставщики опрашиваются параллельно.
//   2. У каждого поставщика свой таймаут perProviderTimeout. Не ответил
//      вовремя — его ответ игнорируется, а токен, переданный в GetPrice,
//      отменяется, чтобы поставщик мог прекратить работу.
//   3. Метод не ждёт дольше таймаута, даже если поставщик игнорирует токен
//      и вообще никогда не отвечает.
//   4. Ошибка поставщика (в том числе брошенная синхронно), null или цена
//      <= 0 — ответ игнорируется.
//   5. Возвращается минимальная цена и имя поставщика. При равных ценах
//      побеждает поставщик, который стоит раньше в списке.
//   6. Никто не дал цену (или поставщиков нет) -> null.
//   7. Внешний cancellationToken передаётся поставщикам (вместе
//      с таймаутом). Если его отменили — метод бросает
//      OperationCanceledException, а не возвращает null.
//   8. providers == null -> ArgumentNullException. perProviderTimeout <= 0
//      -> ArgumentOutOfRangeException. sku пустой -> ArgumentException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что важнее: скорость ответа или
//     самая низкая цена? Что показывать, если не ответил никто?)
//   • Как отличить «отменил пользователь» от «вышел таймаут поставщика»?
//     Почему от этого зависит, бросать исключение или нет?
//   • Что будет, если поставщик не смотрит на токен?
//   • Почему не подходит Task.WhenAny (задача 17)?
//   • Сколько CancellationTokenSource нужно и кто их освобождает?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task97"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Отдельный async-метод «спросить одного поставщика», который
//      возвращает decimal? и не бросает при ошибке и таймауте.
//   2. CancellationTokenSource.CreateLinkedTokenSource(ct) + CancelAfter.
//   3. task.WaitAsync(token) перестаёт ждать задачу, которая не слушает
//      токен.
// ============================================================================

public interface IPriceProvider
{
    string Name { get; }

    Task<decimal?> GetPrice(string sku, CancellationToken cancellationToken);
}

public sealed record BestPrice(string Provider, decimal Price);

public class PriceAggregator
{
    public PriceAggregator(IReadOnlyList<IPriceProvider> providers, TimeSpan perProviderTimeout)
    {
        throw new NotImplementedException();
    }

    public Task<BestPrice?> GetBestPriceAsync(string sku, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
