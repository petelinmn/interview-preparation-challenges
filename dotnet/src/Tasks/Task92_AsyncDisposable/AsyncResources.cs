namespace Tasks.Task92_AsyncDisposable;

// ============================================================================
// Задача 92: IAsyncDisposable, await using и await foreach
// ============================================================================
//
// Ознакомительная задача: освобождение ресурсов, которое само требует await
// (сбросить буфер в сеть, закрыть соединение).
//
// 1. AsyncConnection : IAsyncDisposable — пишет события в переданный лог:
//    • OpenAsync()     -> "open";
//    • DisposeAsync()  -> "flush", затем "close" (между ними await
//                         Task.Yield(): закрытие реально асинхронно).
//    Повторный DisposeAsync ничего не делает.
//
// 2. AsyncResources.WithConnectionAsync(log, work):
//    создаёт соединение, вызывает OpenAsync, выполняет work(connection),
//    возвращает результат. Соединение закрывается ВСЕГДА, в том числе при
//    исключении в work (используй `await using`).
//    Порядок для успеха: open, flush, close.
//
// 3. AsyncResources.SumFirstAsync(source, count):
//    Суммирует первые count элементов IAsyncEnumerable<int> (`await foreach`
//    с досрочным выходом). После выхода источник ДОЛЖЕН быть освобождён
//    (его блок finally выполнился). count <= 0 -> 0, и источник даже
//    не должен начать перебор.
//
// Подумай, прежде чем писать:
//   • Во что компилируется `await using`? Чем DisposeAsync отличается от
//     Dispose и возвращает ValueTask?
//   • Что происходит с асинхронным итератором при break в await foreach?
//   • Если класс владеет асинхронным ресурсом, должен ли он реализовывать
//     оба интерфейса, IDisposable и IAsyncDisposable?
//   • Что будет, если вызвать синхронный Dispose у ресурса, который
//     умеет закрываться только асинхронно?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task92_"
// ============================================================================

public sealed class AsyncConnection : IAsyncDisposable
{
    public AsyncConnection(List<string> log) => throw new NotImplementedException();

    public Task OpenAsync() => throw new NotImplementedException();

    public ValueTask DisposeAsync() => throw new NotImplementedException();
}

public static class AsyncResources
{
    public static Task<T> WithConnectionAsync<T>(List<string> log, Func<AsyncConnection, Task<T>> work) =>
        throw new NotImplementedException();

    public static Task<int> SumFirstAsync(IAsyncEnumerable<int> source, int count) =>
        throw new NotImplementedException();
}
