namespace Tasks.Task54_ChunkedWriter.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 54. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Span<T> — ref struct: живёт только на стеке, поэтому его нельзя держать в
// async-методе (между await стек освобождается), в поле класса и в лямбде.
// Memory<T> — обычная структура (ссылка на объект + смещение + длина): её
// можно хранить и передавать через await. Когда нужен быстрый доступ к
// элементам, из неё берут .Span в синхронном участке кода.
//
// Slice(offset, length) создаёт новую структуру, указывающую на ту же память:
// копирования данных нет, и изменения видны в исходном массиве.
//
// ReadOnlyMemory<byte> в параметре принимает и byte[], и часть массива
// (ArraySegment), и string.AsMemory(), и нативную память без копий.
//
// Перегрузка WriteAsync(ReadOnlyMemory<byte>, ct) возвращает ValueTask:
// синхронно завершившаяся запись не аллоцирует Task.
// ============================================================================

public static class ChunkedWriter
{
    public static async Task WriteInChunksAsync(
        Stream stream,
        ReadOnlyMemory<byte> data,
        int chunkSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfLessThan(chunkSize, 1);

        var offset = 0;
        while (offset < data.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var length = Math.Min(chunkSize, data.Length - offset);
            await stream.WriteAsync(data.Slice(offset, length), cancellationToken);
            offset += length;
        }
    }
}
