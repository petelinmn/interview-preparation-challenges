namespace Tasks.InterviewTasks.Task122_TenantBulkhead.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 122. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько клиентов? Если десятки тысяч, запись на каждого должна быть
//     дешёвой и удаляться, когда клиент неактивен.
//   • Лимиты одинаковые или зависят от тарифа?
//   • Что лучше для клиента: сразу 429 или подождать в очереди?
//     Короткая очередь сглаживает всплески, длинная — только прячет
//     перегрузку и растит время ответа.
//
// Название. Bulkhead — переборка в корпусе корабля: пробоина в одном
// отсеке не топит весь корабль. Здесь отсек — клиент.
//
// Устройство:
//   • на клиента — SemaphoreSlim(maxConcurrentPerTenant) и счётчик
//     Admitted = выполняются + ждут;
//   • общий SemaphoreSlim(maxConcurrentTotal).
//
// Проверка «можно ли встать в очередь» и увеличение счётчика идут под
// одним lock. Иначе два вызова одновременно увидят «есть одно место»
// и оба встанут. CurrentCount семафора для этого не годится: он
// показывает свободные слоты, но не знает про ждущих.
//
// Порядок захвата: сначала слот клиента, потом общий. Если наоборот,
// клиент A с тысячей вызовов займёт все общие слоты, пока ждёт свои,
// и клиент B будет стоять за ним — ровно то, от чего защищаемся.
// При нашем порядке за общий слот соревнуются не больше
// maxConcurrentPerTenant вызовов каждого клиента.
//
// Освобождение — в обратном порядке, в finally. Отмена во время ожидания
// любого из семафоров проходит через тот же finally: освобождаем только
// то, что успели взять (флаги tenantTaken / globalTaken).
//
// Удаление записи. Admitted == 0 значит, что никто не держит и не ждёт
// семафор клиента. Удаляем под тем же lock, под которым новые вызовы
// берут запись, — гонки нет. Следующий вызов этого клиента создаст новую
// запись.
//
// Что обычно спрашивают дальше:
//   • Справедливость между клиентами за общий слот: SemaphoreSlim
//     не гарантирует FIFO. Нужна очередь по кругу (round-robin).
//   • Разные лимиты по тарифам: словарь настроек вместо констант.
//   • Готовое решение: System.Threading.RateLimiting.PartitionedRateLimiter
//     с ConcurrencyLimiter на раздел.
// ============================================================================

public sealed class BulkheadRejectedException(string tenant)
    : Exception($"Tenant '{tenant}' is over its limit.")
{
    public string Tenant { get; } = tenant;
}

public class TenantBulkhead
{
    private sealed class TenantState(int maxConcurrent)
    {
        public readonly SemaphoreSlim Slots = new(maxConcurrent, maxConcurrent);
        public int Admitted;
    }

    private readonly int _perTenant;
    private readonly int _maxAdmittedPerTenant;
    private readonly SemaphoreSlim _global;
    private readonly Dictionary<string, TenantState> _tenants = new();

    public TenantBulkhead(int maxConcurrentPerTenant, int maxQueuePerTenant, int maxConcurrentTotal)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrentPerTenant, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maxQueuePerTenant);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxConcurrentTotal, 1);

        _perTenant = maxConcurrentPerTenant;
        _maxAdmittedPerTenant = maxConcurrentPerTenant + maxQueuePerTenant;
        _global = new SemaphoreSlim(maxConcurrentTotal, maxConcurrentTotal);
    }

    public int TrackedTenants
    {
        get { lock (_tenants) return _tenants.Count; }
    }

    public async Task<T> ExecuteAsync<T>(
        string tenant,
        Func<CancellationToken, Task<T>> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenant);
        ArgumentNullException.ThrowIfNull(action);

        var state = Admit(tenant);
        var tenantTaken = false;
        var globalTaken = false;
        try
        {
            await state.Slots.WaitAsync(cancellationToken);
            tenantTaken = true;
            await _global.WaitAsync(cancellationToken);
            globalTaken = true;

            return await action(cancellationToken);
        }
        finally
        {
            if (globalTaken) _global.Release();
            if (tenantTaken) state.Slots.Release();
            Leave(tenant, state);
        }
    }

    private TenantState Admit(string tenant)
    {
        lock (_tenants)
        {
            if (!_tenants.TryGetValue(tenant, out var state))
                _tenants[tenant] = state = new TenantState(_perTenant);

            if (state.Admitted >= _maxAdmittedPerTenant)
                throw new BulkheadRejectedException(tenant);

            state.Admitted++;
            return state;
        }
    }

    private void Leave(string tenant, TenantState state)
    {
        lock (_tenants)
        {
            if (--state.Admitted == 0)
            {
                _tenants.Remove(tenant);
                state.Slots.Dispose();
            }
        }
    }
}
