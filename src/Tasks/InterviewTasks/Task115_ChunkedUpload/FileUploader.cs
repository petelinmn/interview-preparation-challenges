namespace Tasks.InterviewTasks.Task115_ChunkedUpload;

// ============================================================================
// Задача 115: загрузка большого файла по частям с докачкой
// ============================================================================
//
// Контекст. Клиент загружает видео на сервер. Файл большой, связь рвётся.
// Сервер принимает файл частями (chunks): сначала открыть загрузку, потом
// отправить части, потом завершить её с контрольной суммой. Если связь
// оборвалась, загрузку можно продолжить: сервер знает, какие части уже
// получил.
//
// Требования:
//   1. UploadAsync(fileName, content, resumeUploadId) возвращает
//      UploadResult. fileName пустой или content пустой -> ArgumentException.
//   2. Файл режется на части по chunkSize байт (последняя может быть
//      меньше). Индексы частей с 0.
//   3. resumeUploadId == null -> новая загрузка: StartUpload(fileName,
//      размер). Иначе — продолжение: GetReceivedChunks(uploadId), и части
//      из этого набора не отправляются повторно.
//   4. Части отправляются по одной, по возрастанию индекса.
//   5. Если отправка части упала (любое исключение, кроме отмены), она
//      повторяется, всего не больше 1 + maxRetriesPerChunk попыток.
//      Не получилось -> UploadFailedException с UploadId, индексом части
//      и последней ошибкой в InnerException. Остальные части уже не
//      отправляются. Клиент сможет продолжить по этому UploadId.
//   6. После всех частей — Complete(uploadId, sha256) где sha256 —
//      SHA-256 всего файла в нижнем регистре hex.
//   7. ChunksSent — сколько частей отправлено в этот вызов, ChunksSkipped —
//      сколько пропущено, потому что сервер их уже получил.
//   8. Отмена -> OperationCanceledException без повторов.
//   9. chunkSize < 1 или maxRetriesPerChunk < 0 ->
//      ArgumentOutOfRangeException, server null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Какой размер части? Можно ли
//     слать части параллельно? Как долго сервер хранит незавершённую
//     загрузку?)
//   • Зачем сервер считает контрольную сумму, если части дошли без ошибок?
//   • Как вырезать часть из массива без копирования?
//   • Что должно быть в исключении, чтобы клиент мог продолжить?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task115"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Число частей: (length + chunkSize - 1) / chunkSize.
//   2. content.AsMemory(offset, length) — срез без копирования.
//   3. Convert.ToHexStringLower(SHA256.HashData(content)).
// ============================================================================

public interface IUploadServer
{
    Task<string> StartUpload(string fileName, long size, CancellationToken cancellationToken);
    Task<IReadOnlySet<int>> GetReceivedChunks(string uploadId, CancellationToken cancellationToken);
    Task UploadChunk(string uploadId, int index, ReadOnlyMemory<byte> data, CancellationToken cancellationToken);
    Task Complete(string uploadId, string sha256Hex, CancellationToken cancellationToken);
}

public sealed record UploadResult(string UploadId, int ChunksSent, int ChunksSkipped);

public sealed class UploadFailedException(string uploadId, int chunkIndex, Exception inner)
    : Exception($"Upload {uploadId} failed at chunk {chunkIndex}.", inner)
{
    public string UploadId { get; } = uploadId;
    public int ChunkIndex { get; } = chunkIndex;
}

public class FileUploader
{
    public FileUploader(IUploadServer server, int chunkSize = 1024 * 1024, int maxRetriesPerChunk = 2)
    {
        throw new NotImplementedException();
    }

    public Task<UploadResult> UploadAsync(
        string fileName,
        byte[] content,
        string? resumeUploadId = null,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
