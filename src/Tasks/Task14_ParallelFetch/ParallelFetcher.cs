namespace Tasks.Task14_ParallelFetch;

// ============================================================================
// Задача 14: параллельная загрузка с Task.WhenAll
// ============================================================================
//
// Контекст. Странице нужны данные с нескольких адресов. Грузить по очереди
// долго, а падение одного адреса не должно терять результаты остальных.
//
// Требования:
//   1. Все загрузки выполняются одновременно, а не по очереди.
//   2. Результаты идут в том же порядке, что и urls (дубликаты не убираются).
//   3. Ошибка одной загрузки (в том числе брошенная синхронно) попадает
//      в FetchResult.Error этого адреса, остальные не страдают.
//   4. cancellationToken передаётся в fetch. Если он отменён — метод бросает
//      OperationCanceledException. Уже отменённый токен — fetch не вызывается.
//   5. OperationCanceledException из fetch при НЕотменённом токене (например,
//      таймаут HttpClient) — обычная ошибка этого адреса.
//   6. urls перечисляется один раз.
//   7. urls == null или fetch == null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Чем await в цикле foreach отличается от Task.WhenAll?
//   • Что вернёт await Task.WhenAll, если упали две задачи из пяти?
//   • Почему опасно передавать в WhenAll ленивый Select и потом перечислять
//     его ещё раз?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task14"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Напиши отдельный async-метод "загрузить один адрес", который не бросает,
//      а возвращает FetchResult.
//   2. Фильтр исключений: catch (Exception e) when (...).
// ============================================================================

public sealed record FetchResult(string Url, string? Content, Exception? Error)
{
    public bool IsSuccess => Error is null;
}

public static class ParallelFetcher
{
    public static Task<IReadOnlyList<FetchResult>> FetchAllAsync(
        IEnumerable<string> urls,
        Func<string, CancellationToken, Task<string>> fetch,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
