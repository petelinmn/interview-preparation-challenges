namespace Tasks.InterviewTasks.Task119_LeasedJob.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 119. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Что, если job не слушает токен? Тогда «немедленно остановить» не
//     получится, и два экземпляра какое-то время будут работать вместе.
//     Защита — fencing token: хранилище выдаёт растущий номер аренды,
//     и база отвергает записи со старым номером.
//   • Чьи часы считают TTL? Если часы экземпляра и хранилища расходятся,
//     аренда может истечь раньше, чем мы думаем. Поэтому продлеваем
//     с большим запасом.
//   • Что делать после LeaseLost: перезапуск по расписанию или сразу?
//
// Устройство:
//
//   TryAcquire ──> job(jobToken) ─────────────────────────> конец job
//              └─> цикл: delay(ttl/3) -> Renew -> ...    <- отмена renewToken
//                         └─ неудача -> lost = true, отменить jobToken
//
// Два источника токенов:
//   • jobCts связан с токеном вызывающего: его отменяет и вызывающий,
//     и цикл продления при потере аренды;
//   • renewCts — только для цикла продления. Его отменяем, когда job
//     закончилась, чтобы цикл не продлевал аренду, которая больше не нужна.
//
// Почему ttl / 3. Продление может тормозить или упасть по сети.
// Если продлевать за миг до истечения, одна задержка — и аренда ушла.
// При ttl / 3 есть время ещё на одну-две попытки.
//
// Почему не Release после потери. Аренду мог уже взять другой экземпляр.
// Хорошее хранилище проверит owner, но полагаться на это не стоит: наш
// Release не должен даже теоретически снять чужую аренду.
//
// Порядок завершения. Сначала дождаться job, потом остановить цикл
// продления и дождаться его, и только потом решать результат. Так после
// возврата из RunAsync ничего не работает в фоне. И Release не произойдёт
// раньше, чем job действительно закончилась.
//
// Release через CancellationToken.None и в try/catch: если вызывающий
// отменил работу, аренду всё равно надо отпустить, а ошибка Release
// не важнее результата job (аренда истечёт сама по TTL).
//
// Что обычно спрашивают дальше:
//   • Fencing token, как его передать в job и проверить в базе.
//   • Реализация хранилища на Redis (SET NX PX + проверка owner в Lua)
//     или на SQL (UPDATE ... WHERE owner = @me OR expires_at < now()).
//   • Готовые решения: Kubernetes Lease, etcd, ZooKeeper.
// ============================================================================

public interface ILeaseStore
{
    Task<bool> TryAcquire(string name, string owner, TimeSpan ttl, CancellationToken cancellationToken);
    Task<bool> Renew(string name, string owner, TimeSpan ttl, CancellationToken cancellationToken);
    Task Release(string name, string owner, CancellationToken cancellationToken);
}

public enum JobRunResult
{
    Completed,
    NotAcquired,
    LeaseLost,
}

public class LeasedJobRunner
{
    private readonly ILeaseStore _store;
    private readonly string _owner;
    private readonly TimeSpan _ttl;
    private readonly Func<TimeSpan, CancellationToken, Task> _delay;

    public LeasedJobRunner(
        ILeaseStore store,
        string owner,
        TimeSpan ttl,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(owner);
        if (ttl <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(ttl));

        _store = store;
        _owner = owner;
        _ttl = ttl;
        _delay = delay ?? ((duration, ct) => Task.Delay(duration, ct));
    }

    public async Task<JobRunResult> RunAsync(
        string leaseName,
        Func<CancellationToken, Task> job,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(leaseName);
        ArgumentNullException.ThrowIfNull(job);

        if (!await _store.TryAcquire(leaseName, _owner, _ttl, cancellationToken))
            return JobRunResult.NotAcquired;

        using var jobCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var renewCts = new CancellationTokenSource();
        var leaseLost = false;

        var renewTask = RenewLoopAsync(leaseName, renewCts.Token, () =>
        {
            leaseLost = true;
            jobCts.Cancel();
        });

        Exception? jobError = null;
        try
        {
            await RunJobAsync(job, jobCts.Token);
        }
        catch (Exception ex)
        {
            jobError = ex;
        }

        renewCts.Cancel();
        await renewTask; // Никогда не бросает.

        if (Volatile.Read(ref leaseLost))
            return JobRunResult.LeaseLost;

        await ReleaseQuietlyAsync(leaseName);

        cancellationToken.ThrowIfCancellationRequested();
        if (jobError is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(jobError);

        return JobRunResult.Completed;
    }

    private static async Task RunJobAsync(Func<CancellationToken, Task> job, CancellationToken cancellationToken)
    {
        await job(cancellationToken);
    }

    private async Task RenewLoopAsync(string leaseName, CancellationToken stop, Action onLost)
    {
        var interval = _ttl / 3;
        try
        {
            while (true)
            {
                await _delay(interval, stop);

                bool renewed;
                try
                {
                    renewed = await _store.Renew(leaseName, _owner, _ttl, stop);
                }
                catch (Exception) when (!stop.IsCancellationRequested)
                {
                    renewed = false;
                }

                if (!renewed)
                {
                    onLost();
                    return;
                }
            }
        }
        catch (Exception) when (stop.IsCancellationRequested)
        {
            // Job закончилась — продлевать больше не нужно.
        }
    }

    private async Task ReleaseQuietlyAsync(string leaseName)
    {
        try
        {
            await _store.Release(leaseName, _owner, CancellationToken.None);
        }
        catch (Exception)
        {
            // Аренда истечёт сама по TTL. В реальном коде — лог.
        }
    }
}
