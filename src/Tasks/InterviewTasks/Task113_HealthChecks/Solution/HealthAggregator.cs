namespace Tasks.InterviewTasks.Task113_HealthChecks.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 113. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Какие зависимости критичны? Без базы сервис бесполезен, без кэша —
//     просто медленнее.
//   • Что балансировщик делает с Degraded: оставляет в ротации или нет?
//   • Как часто дёргают /health? Если часто, а проверки дорогие,
//     результат стоит кэшировать на пару секунд.
//
// Время ответа = max(время проверки, таймаут), а не сумма. Все проверки
// стартуют сразу, Task.WhenAll ждёт самую долгую, а таймаут обрезает
// зависшие.
//
// Таймаут. Связанный токен с CancelAfter передаётся в проверку. Проверка
// может его не слушать (старый драйвер, синхронный код внутри), поэтому
// поверх стоит WaitAsync(token): мы перестаём ждать, даже если она ещё
// работает. Сама зависшая задача доработает в фоне. Её исключение уже
// никто не увидит, это нормально для health-check.
//
// Таймаут или отмена вызывающим? Оба приходят как
// OperationCanceledException. Различаем по исходному токену: если он
// отменён — это вызывающий, исключение летит наружу; иначе сработал наш
// CancelAfter, и это TimedOut.
//
// Синхронное исключение. Если Check бросает до первого await, вызов
// check.Check(...) бросит прямо в нашем методе. RunOneAsync объявлен
// async, поэтому исключение попадает в его catch и превращается в Failed,
// а не роняет весь CheckAsync.
//
// Что обычно спрашивают дальше:
//   • Кэш результата на N секунд и защита от одновременных проверок
//     (см. задачи 99, 108).
//   • Разделение liveness (процесс жив) и readiness (готов принимать
//     трафик). Liveness обычно не проверяет зависимости вовсе.
//   • Готовое решение — Microsoft.Extensions.Diagnostics.HealthChecks.
// ============================================================================

public interface IHealthCheck
{
    string Name { get; }
    bool IsCritical { get; }
    Task<bool> Check(CancellationToken cancellationToken);
}

public enum CheckOutcome
{
    Healthy,
    Failed,
    TimedOut,
}

public enum HealthStatus
{
    Healthy,
    Degraded,
    Unhealthy,
}

public sealed record HealthEntry(string Name, CheckOutcome Outcome);

public sealed record HealthReport(HealthStatus Status, IReadOnlyList<HealthEntry> Entries);

public class HealthAggregator
{
    private readonly IHealthCheck[] _checks;
    private readonly TimeSpan _timeout;

    public HealthAggregator(IEnumerable<IHealthCheck> checks, TimeSpan perCheckTimeout)
    {
        ArgumentNullException.ThrowIfNull(checks);
        if (perCheckTimeout <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(perCheckTimeout));

        _checks = checks.ToArray();
        if (_checks.Any(c => c is null))
            throw new ArgumentNullException(nameof(checks), "Check must not be null.");

        var duplicate = _checks.GroupBy(c => c.Name).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new ArgumentException($"Duplicate check name '{duplicate.Key}'.", nameof(checks));

        _timeout = perCheckTimeout;
    }

    public async Task<HealthReport> CheckAsync(CancellationToken cancellationToken = default)
    {
        var outcomes = await Task.WhenAll(_checks.Select(c => RunOneAsync(c, cancellationToken)));

        var entries = _checks.Select((c, i) => new HealthEntry(c.Name, outcomes[i])).ToList();

        var status = HealthStatus.Healthy;
        for (var i = 0; i < _checks.Length; i++)
        {
            if (outcomes[i] == CheckOutcome.Healthy)
                continue;
            if (_checks[i].IsCritical)
            {
                status = HealthStatus.Unhealthy;
                break;
            }
            status = HealthStatus.Degraded;
        }

        return new HealthReport(status, entries);
    }

    private async Task<CheckOutcome> RunOneAsync(IHealthCheck check, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(_timeout);

        try
        {
            var ok = await check.Check(timeout.Token).WaitAsync(timeout.Token);
            return ok ? CheckOutcome.Healthy : CheckOutcome.Failed;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && timeout.IsCancellationRequested)
        {
            return CheckOutcome.TimedOut;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return CheckOutcome.Failed;
        }
    }
}
