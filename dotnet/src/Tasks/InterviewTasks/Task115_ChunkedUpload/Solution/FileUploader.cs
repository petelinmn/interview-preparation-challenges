using System.Security.Cryptography;

namespace Tasks.InterviewTasks.Task115_ChunkedUpload.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 115. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Какой размер части? Маленькие части — много запросов, большие —
//     много работы при обрыве. Обычно 5–10 МБ.
//   • Можно ли слать части параллельно? Сервер (как S3 multipart) обычно
//     разрешает, и это сильно ускоряет загрузку.
//   • Сколько живёт незавершённая загрузка на сервере?
//   • Файл в памяти или на диске? Для гигабайтов нужен Stream, а не byte[].
//
// Схема:
//
//   StartUpload / GetReceivedChunks -> для каждой части: пропустить или
//   отправить с повторами -> Complete(sha256)
//
// Докачка. Сервер помнит, какие части получил. Клиент спрашивает набор
// и пропускает их. Части, которые сервер считает полученными, но которых
// нет в файле (индекс за пределами), просто не встретятся в цикле.
//
// Срез без копирования. content.AsMemory(offset, length) — это окно
// в тот же массив. Для файла в 1 ГБ копирование каждой части означало бы
// ещё гигабайт аллокаций.
//
// Повторы. Части идемпотентны: повторная отправка той же части с тем же
// индексом просто перезапишет её. Поэтому повтор безопасен. Отмена не
// повторяется: фильтр when (!cancellationToken.IsCancellationRequested).
//
// Исключение несёт UploadId. Без него клиент не смог бы продолжить:
// загрузка открыта на сервере, но клиент не знает её id. ChunkIndex
// полезен для лога.
//
// Контрольная сумма. TCP защищает от порчи байтов в пути, но не от ошибок
// в нашем коде: перепутанный порядок частей, лишняя часть при докачке,
// неверная длина последней части. SHA-256 всего файла на Complete ловит
// всё это разом.
//
// Что обычно спрашивают дальше:
//   • Параллельная отправка частей с лимитом (Parallel.ForEachAsync).
//   • Пауза между повторами (см. задачу 104).
//   • Загрузка из Stream: читать часть в арендованный буфер (ArrayPool)
//     и считать хеш по ходу (IncrementalHash).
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
    private readonly IUploadServer _server;
    private readonly int _chunkSize;
    private readonly int _maxRetries;

    public FileUploader(IUploadServer server, int chunkSize = 1024 * 1024, int maxRetriesPerChunk = 2)
    {
        ArgumentNullException.ThrowIfNull(server);
        ArgumentOutOfRangeException.ThrowIfLessThan(chunkSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(maxRetriesPerChunk);

        _server = server;
        _chunkSize = chunkSize;
        _maxRetries = maxRetriesPerChunk;
    }

    public async Task<UploadResult> UploadAsync(
        string fileName,
        byte[] content,
        string? resumeUploadId = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new ArgumentException("File name is required.", nameof(fileName));
        if (content is null || content.Length == 0)
            throw new ArgumentException("Content is required.", nameof(content));

        string uploadId;
        IReadOnlySet<int> received;
        if (resumeUploadId is null)
        {
            uploadId = await _server.StartUpload(fileName, content.Length, cancellationToken);
            received = new HashSet<int>();
        }
        else
        {
            uploadId = resumeUploadId;
            received = await _server.GetReceivedChunks(uploadId, cancellationToken);
        }

        var chunkCount = (content.Length + _chunkSize - 1) / _chunkSize;
        var sent = 0;
        var skipped = 0;

        for (var index = 0; index < chunkCount; index++)
        {
            if (received.Contains(index))
            {
                skipped++;
                continue;
            }

            var offset = index * _chunkSize;
            var chunk = content.AsMemory(offset, Math.Min(_chunkSize, content.Length - offset));
            await SendChunkAsync(uploadId, index, chunk, cancellationToken);
            sent++;
        }

        var hash = Convert.ToHexStringLower(SHA256.HashData(content));
        await _server.Complete(uploadId, hash, cancellationToken);

        return new UploadResult(uploadId, sent, skipped);
    }

    private async Task SendChunkAsync(string uploadId, int index, ReadOnlyMemory<byte> chunk, CancellationToken cancellationToken)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await _server.UploadChunk(uploadId, index, chunk, cancellationToken);
                return;
            }
            catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
            {
                if (attempt >= _maxRetries)
                    throw new UploadFailedException(uploadId, index, ex);
            }
        }
    }
}
