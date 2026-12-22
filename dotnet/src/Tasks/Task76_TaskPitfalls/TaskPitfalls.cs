namespace Tasks.Task76_TaskPitfalls;

// ============================================================================
// Задача 76: Типичные ловушки Task
// ============================================================================
//
// Ознакомительная задача: три места, где с Task чаще всего ошибаются.
//
// 1. CollectErrorsAsync(operations)
//    Запускает все операции одновременно, ждёт ВСЕ и возвращает сообщения
//    исключений ВСЕХ упавших (в порядке операций). Успешные не дают
//    сообщений. Нельзя просто `await Task.WhenAll(...)` в try/catch:
//    await выбросит только ПЕРВОЕ исключение. Если ни одна не упала —
//    пустой список. Операция, которая бросает исключение синхронно (до
//    первого await), тоже считается упавшей.
//
// 2. FireAndForget(work, onError)
//    Запускает work и сразу возвращает управление (void). Если work
//    бросила исключение (в том числе синхронно), вызывается onError(ex);
//    процесс при этом не падает и ошибка не теряется молча.
//    Нельзя использовать `async void` ради этого.
//
// 3. RunSync(work)
//    Синхронно получает результат асинхронной операции. Если операция
//    упала, наружу должно выйти ИСХОДНОЕ исключение (а не AggregateException,
//    в который заворачивает .Result).
//
// Подумай, прежде чем писать:
//   • Что хранит Task.Exception, и сколько там исключений после WhenAll?
//   • Почему необработанное исключение в `async void` роняет процесс?
//   • Чем .Result отличается от .GetAwaiter().GetResult()?
//   • Почему sync-over-async опасно (deadlock в UI/ASP.NET-контексте)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task76_"
// ============================================================================

public static class TaskPitfalls
{
    public static Task<IReadOnlyList<string>> CollectErrorsAsync(IEnumerable<Func<Task>> operations) =>
        throw new NotImplementedException();

    public static void FireAndForget(Func<Task> work, Action<Exception> onError) =>
        throw new NotImplementedException();

    public static T RunSync<T>(Func<Task<T>> work) => throw new NotImplementedException();
}
