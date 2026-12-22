namespace Tasks.InterviewTasks.Task119_LeasedJob;

// ============================================================================
// Задача 119: фоновая работа под арендой (lease)
// ============================================================================
//
// Контекст. Сервис запущен в нескольких экземплярах. Ночной пересчёт
// должен выполнять ровно один из них. Для этого есть хранилище аренд:
// кто первым взял аренду на имя "nightly-recalc", тот и работает. Аренда
// выдаётся на время (TTL) и истекает сама, если владелец умер. Пока работа
// идёт, аренду нужно продлевать. Если продлить не удалось, аренду мог
// забрать другой экземпляр — работу нужно немедленно остановить.
//
// Требования:
//   1. RunAsync(leaseName, job) возвращает JobRunResult.
//      leaseName пустой -> ArgumentException, job null ->
//      ArgumentNullException.
//   2. TryAcquire вернул false -> NotAcquired, job не запускается.
//   3. Пока job работает, аренда продлевается каждые ttl / 3:
//      пауза через переданную функцию delay, затем Renew.
//   4. Renew вернул false или бросил исключение -> аренда потеряна:
//      токен job отменяется, метод дожидается окончания job и возвращает
//      LeaseLost. Release не вызывается (аренда уже не наша). Ошибки job
//      в этом случае наружу не летят.
//   5. job завершилась успешно -> продление останавливается, Release,
//      Completed.
//   6. job бросила исключение -> продление останавливается, Release,
//      исключение пробрасывается как есть.
//   7. Отмена вызывающим -> отменяется токен job, после её окончания
//      Release, затем OperationCanceledException.
//   8. Release вызывается с CancellationToken.None. Его ошибка не должна
//      подменить результат или исключение job — она игнорируется.
//   9. После возврата из RunAsync никакой фоновой работы не остаётся:
//      ни job, ни цикла продления.
//  10. Конструктор: зависимость или owner null/пустой -> исключение,
//      ttl <= 0 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что, если job не слушает токен?
//     Насколько точны часы в хранилище аренд? Можно ли запускать job
//     повторно после потери аренды?)
//   • Почему продлевать надо заметно раньше истечения, а не за миг до него?
//   • Почему нельзя вызывать Release, если аренда потеряна?
//   • Как остановить цикл продления, когда job закончилась?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task119"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Два токена: связанный с вызывающим токен для job и отдельный для
//      цикла продления.
//   2. Цикл продления — отдельный async-метод. Он ставит флаг «потеряна»
//      и отменяет токен job.
//   3. Запусти job через свой async-метод, чтобы синхронное исключение
//      тоже попало в Task.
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
    public LeasedJobRunner(
        ILeaseStore store,
        string owner,
        TimeSpan ttl,
        Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        throw new NotImplementedException();
    }

    public Task<JobRunResult> RunAsync(
        string leaseName,
        Func<CancellationToken, Task> job,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
