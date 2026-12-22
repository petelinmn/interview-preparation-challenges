namespace Tasks.InterviewTasks.Task108_Coalescing.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 108. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Можно ли подождать немного перед пересчётом, чтобы собрать больше
//     изменений? (Тогда это debounce + coalescing.)
//   • Повторять ли упавший пересчёт автоматически?
//   • Несколько экземпляров сервиса? (Тогда «один пересчёт на клиента»
//     требует распределённой блокировки.)
//
// Почему не отдать результат текущего пересчёта. Изменение пришло, когда
// пересчёт уже читал данные. Он мог их не увидеть. Если сказать
// вызывающему «готово», он получит отчёт без своего изменения. Поэтому
// запрос во время пересчёта обслуживает только следующий пересчёт.
//
// Отличие от задачи 99. Там все одновременные запросы получают один и тот
// же результат — значение не зависит от момента запроса. Здесь результат
// зависит от данных на момент старта, поэтому «присоединиться к текущему»
// нельзя, можно только «записаться на следующий».
//
// Отличие от debounce (задача 20): debounce ждёт тишины и может не
// выполниться никогда при постоянном потоке событий. Здесь пересчёты идут
// подряд без пауз, и каждый запрос будет обслужен.
//
// Устройство. На клиента — объект состояния: Pending (один
// TaskCompletionSource для ВСЕХ отложенных запросов). Наличие состояния
// в словаре = «пересчёт идёт». Цикл пересчёта после каждого прогона под
// lock решает: если есть Pending — забрать его и прогнать ещё раз; если
// нет — удалить состояние и выйти. Решение и удаление в одном lock
// закрывают гонку «запрос пришёл ровно в момент окончания»: запрос либо
// увидит состояние и запишется в Pending (и цикл его подберёт), либо не
// увидит и запустит новый цикл.
//
// RunContinuationsAsynchronously: продолжения вызывающих не выполняются
// внутри SetResult в потоке цикла и не задерживают следующий пересчёт.
//
// Что обычно спрашивают дальше:
//   • Остановка планировщика (StopAsync): дождаться текущих, отклонить
//     новые.
//   • Ограничение общего параллелизма: не больше N клиентов одновременно
//     (SemaphoreSlim вокруг Recalculate).
//   • Задержка-накопитель перед стартом (debounce) поверх объединения.
// ============================================================================

public interface IRecalculator
{
    Task Recalculate(string tenantId);
}

public class RecalculationScheduler
{
    private readonly IRecalculator _recalculator;
    private readonly object _lock = new();
    private readonly Dictionary<string, TenantState> _tenants = new();

    public RecalculationScheduler(IRecalculator recalculator)
    {
        ArgumentNullException.ThrowIfNull(recalculator);
        _recalculator = recalculator;
    }

    public int TrackedTenants
    {
        get { lock (_lock) return _tenants.Count; }
    }

    public Task RequestAsync(string tenantId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tenantId);

        TenantState state;
        TaskCompletionSource first;
        lock (_lock)
        {
            if (_tenants.TryGetValue(tenantId, out var running))
            {
                // Пересчёт идёт: записываемся на следующий (один на всех).
                running.Pending ??= NewSource();
                return running.Pending.Task;
            }

            state = new TenantState();
            _tenants[tenantId] = state;
            first = NewSource();
        }

        // Вне lock: Recalculate может выполнить синхронную часть в этом потоке.
        _ = RunLoopAsync(tenantId, state, first);
        return first.Task;
    }

    private async Task RunLoopAsync(string tenantId, TenantState state, TaskCompletionSource current)
    {
        while (true)
        {
            try
            {
                await _recalculator.Recalculate(tenantId);
                current.SetResult();
            }
            catch (Exception e)
            {
                current.SetException(e);
            }

            lock (_lock)
            {
                if (state.Pending is null)
                {
                    _tenants.Remove(tenantId);
                    return;
                }

                current = state.Pending;
                state.Pending = null;
            }
        }
    }

    private static TaskCompletionSource NewSource() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    private sealed class TenantState
    {
        public TaskCompletionSource? Pending { get; set; }
    }
}
