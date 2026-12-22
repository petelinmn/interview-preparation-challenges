using Tasks.InterviewTasks.Task124_AvatarUpload;

namespace Tasks.Tests;

public class Task124_AvatarServiceTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Env : IImageProcessor, IBlobStorage, IUserProfiles
    {
        public readonly List<string> Log = new();
        public readonly Dictionary<long, string?> Avatars = new() { [1] = "old-blob" };
        public readonly HashSet<string> Blobs = new() { "old-blob" };
        public int ResizeSize;
        public byte[]? Uploaded;
        public string? UploadedType;
        public CancellationToken DeleteToken = new(true);
        public Exception? SetError;
        public Exception? DeleteError;
        private int _next;

        public AvatarService Service => new(this, this, this);

        public Task<byte[]> ResizeToSquare(byte[] image, int size, CancellationToken cancellationToken)
        {
            Log.Add("resize");
            ResizeSize = size;
            return Task.FromResult(new byte[] { 42, (byte)image.Length });
        }

        public Task<string> Upload(byte[] data, string contentType, CancellationToken cancellationToken)
        {
            var id = "blob" + ++_next;
            Log.Add("upload " + id);
            Uploaded = data;
            UploadedType = contentType;
            Blobs.Add(id);
            return Task.FromResult(id);
        }

        public Task Delete(string blobId, CancellationToken cancellationToken)
        {
            Log.Add("delete " + blobId);
            DeleteToken = cancellationToken;
            if (DeleteError is not null) return Task.FromException(DeleteError);
            Blobs.Remove(blobId);
            return Task.CompletedTask;
        }

        public Task<string?> GetAvatarId(long userId, CancellationToken cancellationToken)
        {
            Log.Add("get");
            return Avatars.TryGetValue(userId, out var id)
                ? Task.FromResult(id)
                : Task.FromException<string?>(new KeyNotFoundException("no profile"));
        }

        public Task SetAvatarId(long userId, string blobId, CancellationToken cancellationToken)
        {
            Log.Add("set " + blobId);
            if (SetError is not null) return Task.FromException(SetError);
            Avatars[userId] = blobId;
            return Task.CompletedTask;
        }
    }

    private static readonly byte[] Image = [1, 2, 3];

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var env = new Env();
        Assert.Throws<ArgumentNullException>(() => new AvatarService(null!, env, env));
        Assert.Throws<ArgumentNullException>(() => new AvatarService(env, null!, env));
        Assert.Throws<ArgumentNullException>(() => new AvatarService(env, env, null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyImage_Throws()
    {
        var env = new Env();
        await Assert.ThrowsAsync<ArgumentException>(() => env.Service.UpdateAvatarAsync(1, [], "image/png"));
        await Assert.ThrowsAsync<ArgumentException>(() => env.Service.UpdateAvatarAsync(1, null!, "image/png"));
        Assert.Empty(env.Log);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("image/gif")]
    [InlineData("text/html")]
    [InlineData("")]
    [InlineData(null)]
    public async Task UnsupportedType_NoCalls(string? type)
    {
        var env = new Env();
        var result = await env.Service.UpdateAvatarAsync(1, Image, type!);

        Assert.Equal(new AvatarResult(AvatarStatus.UnsupportedType), result);
        Assert.Empty(env.Log);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("image/png")]
    [InlineData("IMAGE/PNG")]
    [InlineData("image/jpeg")]
    [InlineData("Image/Jpeg")]
    public async Task SupportedTypes_CaseInsensitive(string type)
    {
        var env = new Env();
        var result = await env.Service.UpdateAvatarAsync(1, Image, type);
        Assert.Equal(AvatarStatus.Updated, result.Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task TooLarge_NoCalls()
    {
        var env = new Env();
        var result = await env.Service.UpdateAvatarAsync(1, new byte[AvatarService.MaxBytes + 1], "image/png");

        Assert.Equal(new AvatarResult(AvatarStatus.TooLarge), result);
        Assert.Empty(env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExactlyMaxBytes_IsAllowed()
    {
        var env = new Env();
        var result = await env.Service.UpdateAvatarAsync(1, new byte[AvatarService.MaxBytes], "image/png");
        Assert.Equal(AvatarStatus.Updated, result.Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HappyPath_StepsInOrder()
    {
        var env = new Env();
        var result = await env.Service.UpdateAvatarAsync(1, Image, "image/png");

        Assert.Equal(new AvatarResult(AvatarStatus.Updated, "blob1"), result);
        Assert.Equal(["get", "resize", "upload blob1", "set blob1", "delete old-blob"], env.Log);
        Assert.Equal(AvatarService.AvatarSize, env.ResizeSize);
        Assert.Equal(new byte[] { 42, 3 }, env.Uploaded);
        Assert.Equal("blob1", env.Avatars[1]);
        Assert.DoesNotContain("old-blob", env.Blobs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UploadsWithCanonicalContentType()
    {
        var env = new Env();
        await env.Service.UpdateAvatarAsync(1, Image, "IMAGE/JPEG");
        Assert.Equal("image/jpeg", env.UploadedType);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoOldAvatar_NothingDeleted()
    {
        var env = new Env();
        env.Avatars[2] = null;

        await env.Service.UpdateAvatarAsync(2, Image, "image/png");

        Assert.DoesNotContain(env.Log, l => l.StartsWith("delete"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnknownProfile_Propagates_BeforeAnyWork()
    {
        var env = new Env();
        await Assert.ThrowsAsync<KeyNotFoundException>(() => env.Service.UpdateAvatarAsync(99, Image, "image/png"));
        Assert.Equal(["get"], env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SetFails_NewBlobDeleted_OriginalErrorThrown_OldKept()
    {
        var env = new Env();
        env.SetError = new TimeoutException("db");

        var ex = await Assert.ThrowsAsync<TimeoutException>(() => env.Service.UpdateAvatarAsync(1, Image, "image/png"));

        Assert.Equal("db", ex.Message);
        Assert.Equal(["get", "resize", "upload blob1", "set blob1", "delete blob1"], env.Log);
        Assert.Equal("old-blob", env.Avatars[1]);
        Assert.Contains("old-blob", env.Blobs);
        Assert.DoesNotContain("blob1", env.Blobs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SetFails_AndCleanupFails_OriginalErrorStillThrown()
    {
        var env = new Env();
        env.SetError = new TimeoutException("db");
        env.DeleteError = new IOException("storage");

        await Assert.ThrowsAsync<TimeoutException>(() => env.Service.UpdateAvatarAsync(1, Image, "image/png"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CleanupAfterCancellation_UsesUncancelledToken()
    {
        using var cts = new CancellationTokenSource();
        var env = new Env();
        // Фейки токен не проверяют: считаем, что отмена пришла во время записи в профиль.
        env.SetError = new OperationCanceledException(cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            env.Service.UpdateAvatarAsync(1, Image, "image/png", cts.Token));

        Assert.Contains("delete blob1", env.Log);
        Assert.False(env.DeleteToken.IsCancellationRequested);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OldBlobDeleteFails_StillUpdated()
    {
        var env = new Env();
        env.DeleteError = new IOException("storage");

        var result = await env.Service.UpdateAvatarAsync(1, Image, "image/png");

        Assert.Equal(new AvatarResult(AvatarStatus.Updated, "blob1"), result);
        Assert.Equal("blob1", env.Avatars[1]);
    }
}
