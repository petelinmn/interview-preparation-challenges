using System.Runtime.InteropServices;
using Tasks.Task54_ChunkedWriter;

namespace Tasks.Tests;

public class Task54_ChunkedWriterTests
{
    private const int TimeoutMs = 10_000;

    // Запоминает переданные Memory как есть, чтобы проверить, что это срезы исходного массива.
    private sealed class RecordingStream : Stream
    {
        public List<ReadOnlyMemory<byte>> Chunks { get; } = [];
        public List<byte> Written { get; } = [];

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) =>
            Record(buffer.AsMemory(offset, count));

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            await Task.Yield(); // настоящая асинхронность: Memory живёт через await
            Record(buffer);
        }

        private void Record(ReadOnlyMemory<byte> buffer)
        {
            Chunks.Add(buffer);
            Written.AddRange(buffer.ToArray());
        }
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WritesAllBytes_InOrder_InChunks()
    {
        var data = Enumerable.Range(0, 10).Select(i => (byte)i).ToArray();
        var stream = new RecordingStream();

        await ChunkedWriter.WriteInChunksAsync(stream, data, 4);

        Assert.Equal(data, stream.Written);
        Assert.Equal([4, 4, 2], stream.Chunks.Select(c => c.Length));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Chunks_AreSlicesOfTheOriginalArray_NotCopies()
    {
        var data = new byte[10];
        var stream = new RecordingStream();

        await ChunkedWriter.WriteInChunksAsync(stream, data, 4);

        var offsets = new List<int>();
        foreach (var chunk in stream.Chunks)
        {
            Assert.True(MemoryMarshal.TryGetArray(chunk, out var segment));
            Assert.Same(data, segment.Array);
            offsets.Add(segment.Offset);
        }

        Assert.Equal([0, 4, 8], offsets);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Slice_OfLargerMemory_IsRespected()
    {
        var buffer = new byte[] { 9, 9, 1, 2, 3, 9 };
        var stream = new RecordingStream();

        await ChunkedWriter.WriteInChunksAsync(stream, buffer.AsMemory(2, 3), 2);

        Assert.Equal([1, 2, 3], stream.Written);
        Assert.Equal([2, 1], stream.Chunks.Select(c => c.Length));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(10)]
    [InlineData(100)]
    [InlineData(int.MaxValue)]
    public async Task ChunkLargerThanData_WritesOnce(int chunkSize)
    {
        var stream = new RecordingStream();

        await ChunkedWriter.WriteInChunksAsync(stream, new byte[10], chunkSize);

        Assert.Single(stream.Chunks);
        Assert.Equal(10, stream.Chunks[0].Length);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyData_WritesNothing()
    {
        var stream = new RecordingStream();

        await ChunkedWriter.WriteInChunksAsync(stream, ReadOnlyMemory<byte>.Empty, 4);

        Assert.Empty(stream.Chunks);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WorksWithMemoryStream()
    {
        var data = Enumerable.Range(0, 1_000).Select(i => (byte)i).ToArray();
        using var target = new MemoryStream();

        await ChunkedWriter.WriteInChunksAsync(target, data, 64);

        Assert.Equal(data, target.ToArray());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_StopsBeforeNextWrite()
    {
        using var cts = new CancellationTokenSource();
        var stream = new RecordingStream();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () =>
        {
            cts.Cancel();
            await ChunkedWriter.WriteInChunksAsync(stream, new byte[10], 2, cts.Token);
        });

        Assert.Empty(stream.Chunks);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidArguments_Throw()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => ChunkedWriter.WriteInChunksAsync(null!, new byte[1], 1));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => ChunkedWriter.WriteInChunksAsync(new MemoryStream(), new byte[1], 0));
    }
}
