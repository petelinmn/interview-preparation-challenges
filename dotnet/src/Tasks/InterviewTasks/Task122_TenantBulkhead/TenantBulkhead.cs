namespace Tasks.InterviewTasks.Task122_TenantBulkhead;

// ============================================================================
// Задача 122: изоляция клиентов (bulkhead) в общем сервисе
// ============================================================================
//
// Контекст. Сервис генерирует отчёты для многих клиентов (tenants). Один
// крупный клиент запустил тысячу отчётов разом — и все остальные клиенты
// встали в очередь за ним. Нужно разделить ресурсы: у каждого клиента свой
// лимит одновременных задач и своя небольшая очередь, поверх — общий
// лимит на весь сервис.
//
// Требования:
//   1. ExecuteAsync(tenant, action) выполняет action и возвращает её
//      результат. tenant пустой -> ArgumentException, action null ->
//      ArgumentNullException.
//   2. У одного клиента одновременно выполняется не больше
//      maxConcurrentPerTenant действий. У всех вместе — не больше
//      maxConcurrentTotal.
//   3. Ждущими считаются вызовы, которые ещё не начали выполняться (ждут
//      свой слот или общий). Если у клиента уже maxConcurrentPerTenant
//      выполняются и maxQueuePerTenant ждут, новый вызов сразу получает
//      BulkheadRejectedException (с именем клиента), action не вызывается.
//   4. Перегрузка одного клиента не мешает другим: пока клиент A забил
//      свои слоты и очередь, вызов клиента B выполняется сразу (если есть
//      общий слот).
//   5. Исключение action пробрасывается как есть, все слоты освобождаются.
//   6. Отмена во время ожидания -> OperationCanceledException, место
//      в очереди освобождается. Токен передаётся и в action.
//   7. Клиенты, у которых ничего не выполняется и никто не ждёт,
//      из памяти удаляются (TrackedTenants).
//   8. Конструктор: любой параметр < 1 (maxQueuePerTenant < 0) ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Сколько клиентов? Нужны ли
//     разные лимиты для разных тарифов? Отказывать сразу или ждать?)
//   • В каком порядке брать слоты — клиента, потом общий, или наоборот?
//     Что будет при обратном порядке, если один клиент забил очередь?
//   • Как посчитать «ждущих», чтобы проверка и увеличение счётчика были
//     атомарными?
//   • Когда безопасно удалить запись клиента?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task122"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Запись клиента: SemaphoreSlim(maxConcurrentPerTenant) и счётчик
//      «выполняется + ждёт». Общий SemaphoreSlim(maxConcurrentTotal).
//   2. Под lock: проверить лимит по счётчику, увеличить его, взять запись.
//   3. Сначала слот клиента, потом общий. Освобождать в обратном порядке
//      в finally, затем уменьшить счётчик и удалить запись, если 0.
// ============================================================================

public sealed class BulkheadRejectedException(string tenant)
    : Exception($"Tenant '{tenant}' is over its limit.")
{
    public string Tenant { get; } = tenant;
}

public class TenantBulkhead
{
    public TenantBulkhead(int maxConcurrentPerTenant, int maxQueuePerTenant, int maxConcurrentTotal)
    {
        throw new NotImplementedException();
    }

    public int TrackedTenants => throw new NotImplementedException();

    public Task<T> ExecuteAsync<T>(
        string tenant,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
