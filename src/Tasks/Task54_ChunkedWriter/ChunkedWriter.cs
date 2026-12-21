namespace Tasks.Task54_ChunkedWriter;

// ============================================================================
// Задача 54: Memory<T> — запись по частям без копирования
// ============================================================================
//
// Контекст. Большой буфер нужно записать в поток порциями (например, по 4 КБ),
// не копируя байты в новые массивы. Метод асинхронный, а значит, Span<byte>
// использовать нельзя — для этого и существует Memory<T>.
//
// Требования:
//   1. WriteInChunksAsync(stream, data, chunkSize) записывает data в stream
//      кусками не больше chunkSize байт, по порядку. Последний кусок может быть
//      короче. Пустые данные — ни одной записи.
//   2. Куски — это СРЕЗЫ исходной памяти (ReadOnlyMemory<byte>.Slice), а не
//      копии: ни одного нового массива с данными. Для записи используется
//      перегрузка stream.WriteAsync(ReadOnlyMemory<byte>, CancellationToken).
//   3. Отмена: если токен отменён, перед очередной записью бросается
//      OperationCanceledException, и больше ничего не пишется.
//   4. stream == null -> ArgumentNullException; chunkSize < 1 ->
//      ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Чем Span<T> отличается от Memory<T>? Почему Span нельзя использовать
//     в async-методе, а Memory можно?
//   • Что такое "срез" и почему он не копирует данные?
//   • Что делает Memory<T>.Span и ReadOnlyMemory<T>.Slice?
//   • Чем ReadOnlyMemory<byte> лучше byte[] в сигнатуре (подсказка: строки,
//     части массивов, нативная память)?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task54_"
// ============================================================================

public static class ChunkedWriter
{
    public static Task WriteInChunksAsync(
        Stream stream,
        ReadOnlyMemory<byte> data,
        int chunkSize,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
