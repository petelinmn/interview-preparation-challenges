namespace Tasks.Task27_CallbackToTask;

// ============================================================================
// Задача 27: обёртка callback-API в Task
// ============================================================================
//
// Контекст. Старая библиотека не умеет async: запрос запускается методом
// begin(query, callback), а ответ приходит в callback(result, error) из
// чужого потока. Нужна обёртка, которую можно await.
//
// Требования:
//   1. error == null — задача завершается значением result, иначе падает
//      с error.
//   2. Если callback вызвали повторно, лишние вызовы игнорируются и не бросают.
//   3. Исключение из самого begin — ошибка задачи.
//   4. Отмена cancellationToken прерывает ожидание; уже отменённый токен —
//      begin не вызывается. Поздний callback после отмены не бросает.
//   5. Код после await не должен выполняться внутри callback (в потоке
//      библиотеки).
//   6. begin == null или query == null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Как создать Task, который завершается "вручную"?
//   • Чем SetResult отличается от TrySetResult?
//   • Что даёт TaskCreationOptions.RunContinuationsAsynchronously?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task27"
//
// Подсказки, если застрянешь (читай по одной):
//   1. TaskCompletionSource<string>.
//   2. cancellationToken.Register(...) позволяет отменить этот источник.
// ============================================================================

public static class CallbackAdapter
{
    public static Task<string> RequestAsync(
        Action<string, Action<string?, Exception?>> begin,
        string query,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
