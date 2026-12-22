using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Tasks.InterviewTasks.Task115_ChunkedUpload;

namespace Tasks.Tests;

public class Task115_FileUploaderTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeServer : IUploadServer
    {
        public readonly List<string> Log = new();
        public readonly List<(int Index, byte[] Data)> Chunks = new();
        public readonly List<ReadOnlyMemory<byte>> RawChunks = new();
        public IReadOnlySet<int> Received = new HashSet<int>();
        public string? CompletedHash;
        public (string Name, long Size)? Started;
        public Func<int, int, CancellationToken, Task>? ChunkHandler; // (index, attempt, ct)
        private readonly Dictionary<int, int> _attempts = new();

        public Task<string> StartUpload(string fileName, long size, CancellationToken cancellationToken)
        {
            Log.Add("start");
            Started = (fileName, size);
            return Task.FromResult("up-1");
        }

        public Task<IReadOnlySet<int>> GetReceivedChunks(string uploadId, CancellationToken cancellationToken)
        {
            Log.Add("received " + uploadId);
            return Task.FromResult(Received);
        }

        public async Task UploadChunk(string uploadId, int index, ReadOnlyMemory<byte> data, CancellationToken cancellationToken)
        {
            Log.Add($"chunk {uploadId} {index}");
            var attempt = _attempts[index] = _attempts.GetValueOrDefault(index) + 1;
            if (ChunkHandler is not null) await ChunkHandler(index, attempt, cancellationToken);
            Chunks.Add((index, data.ToArray()));
            RawChunks.Add(data);
        }

        public Task Complete(string uploadId, string sha256Hex, CancellationToken cancellationToken)
        {
            Log.Add("complete " + uploadId);
            CompletedHash = sha256Hex;
            return Task.CompletedTask;
        }
    }

    private static byte[] Content(int length) => Enumerable.Range(0, length).Select(i => (byte)i).ToArray();

    private static string Sha(byte[] data) => Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new FileUploader(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileUploader(new FakeServer(), chunkSize: 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FileUploader(new FakeServer(), maxRetriesPerChunk: -1));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidatesArguments()
    {
        var uploader = new FileUploader(new FakeServer(), 4);
        await Assert.ThrowsAsync<ArgumentException>(() => uploader.UploadAsync("", Content(3)));
        await Assert.ThrowsAsync<ArgumentException>(() => uploader.UploadAsync("a.bin", []));
        await Assert.ThrowsAsync<ArgumentException>(() => uploader.UploadAsync("a.bin", null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NewUpload_SendsAllChunksInOrder_ThenCompletes()
    {
        var server = new FakeServer();
        var content = Content(10);

        var result = await new FileUploader(server, chunkSize: 4).UploadAsync("video.mp4", content);

        Assert.Equal(new UploadResult("up-1", 3, 0), result);
        Assert.Equal(("video.mp4", 10L), server.Started);
        Assert.Equal(["start", "chunk up-1 0", "chunk up-1 1", "chunk up-1 2", "complete up-1"], server.Log);
        Assert.Equal(content[..4], server.Chunks[0].Data);
        Assert.Equal(content[4..8], server.Chunks[1].Data);
        Assert.Equal(content[8..], server.Chunks[2].Data);
        Assert.Equal(Sha(content), server.CompletedHash);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExactMultipleOfChunkSize_NoEmptyTail()
    {
        var server = new FakeServer();
        var result = await new FileUploader(server, chunkSize: 5).UploadAsync("a.bin", Content(10));

        Assert.Equal(2, result.ChunksSent);
        Assert.All(server.Chunks, c => Assert.Equal(5, c.Data.Length));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SmallFile_SingleChunk()
    {
        var server = new FakeServer();
        var result = await new FileUploader(server).UploadAsync("a.bin", Content(3));
        Assert.Equal(1, result.ChunksSent);
        Assert.Equal(Content(3), server.Chunks.Single().Data);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Chunks_AreSlicesOfOriginalArray_NotCopies()
    {
        var server = new FakeServer();
        var content = Content(10);

        await new FileUploader(server, chunkSize: 4).UploadAsync("a.bin", content);

        Assert.True(MemoryMarshal.TryGetArray(server.RawChunks[1], out var segment));
        Assert.Same(content, segment.Array);
        Assert.Equal(4, segment.Offset);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Resume_SkipsReceivedChunks_DoesNotStartNewUpload()
    {
        var server = new FakeServer { Received = new HashSet<int> { 0, 2 } };
        var content = Content(16);

        var result = await new FileUploader(server, chunkSize: 4).UploadAsync("a.bin", content, resumeUploadId: "up-7");

        Assert.Equal(new UploadResult("up-7", 2, 2), result);
        Assert.Null(server.Started);
        Assert.Equal(["received up-7", "chunk up-7 1", "chunk up-7 3", "complete up-7"], server.Log);
        Assert.Equal(Sha(content), server.CompletedHash);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Resume_UnknownIndicesFromServer_AreIgnored()
    {
        var server = new FakeServer { Received = new HashSet<int> { 0, 1, 99 } };
        var result = await new FileUploader(server, chunkSize: 4).UploadAsync("a.bin", Content(8), "up-7");

        Assert.Equal(new UploadResult("up-7", 0, 2), result);
        Assert.Contains("complete up-7", server.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedChunk_IsRetried()
    {
        var server = new FakeServer
        {
            ChunkHandler = (index, attempt, _) => index == 1 && attempt <= 2
                ? Task.FromException(new IOException("reset"))
                : Task.CompletedTask,
        };

        var result = await new FileUploader(server, chunkSize: 4, maxRetriesPerChunk: 2).UploadAsync("a.bin", Content(12));

        Assert.Equal(3, result.ChunksSent);
        Assert.Equal(3, server.Log.Count(l => l == "chunk up-1 1"));
        Assert.Contains("complete up-1", server.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ChunkFailsTooManyTimes_ThrowsWithUploadIdAndIndex_StopsUpload()
    {
        var server = new FakeServer
        {
            ChunkHandler = (index, _, _) => index == 1
                ? Task.FromException(new IOException("reset"))
                : Task.CompletedTask,
        };

        var ex = await Assert.ThrowsAsync<UploadFailedException>(() =>
            new FileUploader(server, chunkSize: 4, maxRetriesPerChunk: 1).UploadAsync("a.bin", Content(12)));

        Assert.Equal("up-1", ex.UploadId);
        Assert.Equal(1, ex.ChunkIndex);
        Assert.IsType<IOException>(ex.InnerException);
        Assert.Equal(2, server.Log.Count(l => l == "chunk up-1 1"));
        Assert.DoesNotContain("chunk up-1 2", server.Log);
        Assert.DoesNotContain(server.Log, l => l.StartsWith("complete"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoRetries_FailsOnFirstError()
    {
        var server = new FakeServer
        {
            ChunkHandler = (_, _, _) => Task.FromException(new IOException("reset")),
        };

        await Assert.ThrowsAsync<UploadFailedException>(() =>
            new FileUploader(server, chunkSize: 4, maxRetriesPerChunk: 0).UploadAsync("a.bin", Content(8)));
        Assert.Single(server.Log, l => l.StartsWith("chunk"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_NotRetried_Propagates()
    {
        using var cts = new CancellationTokenSource();
        var server = new FakeServer
        {
            ChunkHandler = (index, _, ct) =>
            {
                if (index == 1) cts.Cancel();
                ct.ThrowIfCancellationRequested();
                return Task.CompletedTask;
            },
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new FileUploader(server, chunkSize: 4).UploadAsync("a.bin", Content(12), cancellationToken: cts.Token));

        Assert.Single(server.Log, l => l == "chunk up-1 1");
        Assert.DoesNotContain(server.Log, l => l.StartsWith("complete"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ResumeAfterFailure_FinishesUpload()
    {
        var content = Content(12);
        var failing = new FakeServer
        {
            ChunkHandler = (index, _, _) => index == 2 ? Task.FromException(new IOException()) : Task.CompletedTask,
        };

        var ex = await Assert.ThrowsAsync<UploadFailedException>(() =>
            new FileUploader(failing, chunkSize: 4, maxRetriesPerChunk: 0).UploadAsync("a.bin", content));

        var resumed = new FakeServer { Received = failing.Chunks.Select(c => c.Index).ToHashSet() };
        var result = await new FileUploader(resumed, chunkSize: 4).UploadAsync("a.bin", content, ex.UploadId);

        Assert.Equal(new UploadResult("up-1", 1, 2), result);
        Assert.Equal(Sha(content), resumed.CompletedHash);
    }
}
