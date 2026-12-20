namespace Tasks.Task15_Retry;

// ============================================================================
// Задача 15: повтор асинхронной операции (retry)
// ============================================================================
//
// Контекст. Внешний API иногда отвечает ошибкой, а со второй попытки всё
// проходит. Нужен общий метод, который повторяет операцию с растущей паузой.
//
// Требования:
//   1. action вызывается не более maxAttempts раз; первый успех возвращается сразу.
//   2. Паузы растут вдвое: delay, 2*delay, 4*delay... Первая попытка — без паузы,
//      после последней неудачной паузы нет.
//   3. Если попытки кончились — наружу летит ПОСЛЕДНЕЕ исключение как есть.
//   4. shouldRetry(exception) == false — исключение летит сразу, без повторов.
//      shouldRetry == null — повторяем любую ошибку.
//   5. Отмена cancellationToken прекращает и повторы, и ожидание паузы
//      (OperationCanceledException). Но OperationCanceledException при
//      неотменённом токене (таймаут) — обычная ошибка, её можно повторить.
//   6. Пауза делается через delayAsync, если он передан (так тесты не ждут
//      реальное время), иначе через Task.Delay.
//   7. action == null -> ArgumentNullException; maxAttempts < 1 или
//      delay < 0 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Почему Thread.Sleep в async-методе — плохо?
//   • Чем "throw;" отличается от "throw ex;"?
//   • Какие операции повторять опасно? (Идемпотентность.)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task15"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Цикл for по номеру попытки, внутри try { return await ... }.
//   2. Всё решение о повторе помещается в фильтр catch (...) when (...).
// ============================================================================

public static class Retry
{
    public static Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> action,
        int maxAttempts,
        TimeSpan delay,
        Func<Exception, bool>? shouldRetry = null,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
