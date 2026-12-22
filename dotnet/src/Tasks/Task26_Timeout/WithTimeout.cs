namespace Tasks.Task26_Timeout;

// ============================================================================
// Задача 26: таймаут для асинхронной операции
// ============================================================================
//
// Контекст. Внешний вызов может висеть бесконечно. Ждём не дольше timeout.
//
// Требования:
//   1. Операция успела — возвращается её результат; её ошибки летят как есть.
//   2. Не успела — TimeoutException, а токен операции отменяется. Метод не
//      ждёт её завершения, даже если она не смотрит на токен.
//   3. Отмена cancellationToken вызывающим -> OperationCanceledException
//      (не TimeoutException), токен операции тоже отменяется.
//   4. operation == null -> ArgumentNullException; timeout <= 0 ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Останавливает ли таймаут ожидания саму операцию?
//   • Что происходит с исключением брошенной задачи?
//   • Как отличить таймаут от отмены вызывающим?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task26"
//
// Подсказки, если застрянешь (читай по одной):
//   1. У Task есть WaitAsync(TimeSpan, CancellationToken).
//   2. Токен операции — связанный CancellationTokenSource.
// ============================================================================

public static class WithTimeout
{
    public static Task<T> RunAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        TimeSpan timeout,
        CancellationToken cancellationToken = default)
    {
        // var task = operation(cancellationToken);
        // task.WaitAsync(timeout, cancellationToken);
        throw new ArgumentException();
    }
}
