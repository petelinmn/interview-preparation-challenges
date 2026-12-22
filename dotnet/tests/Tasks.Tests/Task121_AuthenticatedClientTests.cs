using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task121_TokenRefresh;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task121_AuthenticatedClientTests
{
    private const int TimeoutMs = 10_000;

    /// <summary>API, которое принимает только «действующий» токен.</summary>
    private sealed class FakeApi : IApiTransport
    {
        public volatile string ValidToken = "t1";
        public readonly ConcurrentQueue<(string Path, string Token)> Calls = new();
        public bool AlwaysUnauthorized;

        public async Task<ApiResponse> Send(string path, string accessToken, CancellationToken cancellationToken)
        {
            Calls.Enqueue((path, accessToken));
            await Task.Yield();
            return !AlwaysUnauthorized && accessToken == ValidToken
                ? new ApiResponse(200, "ok " + path)
                : new ApiResponse(401, "unauthorized");
        }
    }

    private sealed class FakeTokens : ITokenProvider
    {
        public int Calls;
        public CancellationToken LastToken;
        public Func<int, Task<string>>? Handler; // номер вызова -> токен
        public readonly FakeApi? Api;

        public FakeTokens(FakeApi? api = null) => Api = api;

        public Task<string> Refresh(CancellationToken cancellationToken)
        {
            var n = Interlocked.Increment(ref Calls);
            LastToken = cancellationToken;
            if (Handler is not null) return Handler(n);
            var token = "t" + (n + 1);
            if (Api is not null) Api.ValidToken = token;
            return Task.FromResult(token);
        }
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new AuthenticatedClient(null!, new FakeTokens()));
        Assert.Throws<ArgumentNullException>(() => new AuthenticatedClient(new FakeApi(), null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EmptyPath_Throws()
    {
        var client = new AuthenticatedClient(new FakeApi(), new FakeTokens(), "t1");
        await Assert.ThrowsAnyAsync<ArgumentException>(() => client.SendAsync(""));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidToken_NoRefresh()
    {
        var api = new FakeApi();
        var tokens = new FakeTokens(api);
        var client = new AuthenticatedClient(api, tokens, "t1");

        var response = await client.SendAsync("/a");

        Assert.Equal(new ApiResponse(200, "ok /a"), response);
        Assert.Equal(0, tokens.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoInitialToken_RefreshesFirst()
    {
        var api = new FakeApi { ValidToken = "t2" };
        var tokens = new FakeTokens(api);
        var client = new AuthenticatedClient(api, tokens);

        var response = await client.SendAsync("/a");

        Assert.Equal(200, response.StatusCode);
        Assert.Equal(1, tokens.Calls);
        Assert.Equal([("/a", "t2")], api.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Unauthorized_RefreshesAndRetriesOnce()
    {
        var api = new FakeApi { ValidToken = "fresh" };
        var tokens = new FakeTokens { Handler = _ => Task.FromResult("fresh") };
        var client = new AuthenticatedClient(api, tokens, "expired");

        var response = await client.SendAsync("/a");

        Assert.Equal(200, response.StatusCode);
        Assert.Equal(1, tokens.Calls);
        Assert.Equal([("/a", "expired"), ("/a", "fresh")], api.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnauthorizedAgain_ReturnedWithoutLoop()
    {
        var api = new FakeApi { AlwaysUnauthorized = true };
        var tokens = new FakeTokens(api);
        var client = new AuthenticatedClient(api, tokens, "t1");

        var response = await client.SendAsync("/a");

        Assert.Equal(401, response.StatusCode);
        Assert.Equal(1, tokens.Calls);
        Assert.Equal(2, api.Calls.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NewTokenIsKept_ForNextRequests()
    {
        var api = new FakeApi { ValidToken = "fresh" };
        var tokens = new FakeTokens { Handler = _ => Task.FromResult("fresh") };
        var client = new AuthenticatedClient(api, tokens, "expired");

        await client.SendAsync("/a");
        await client.SendAsync("/b");

        Assert.Equal(1, tokens.Calls);
        Assert.Equal(("/b", "fresh"), api.Calls.Last());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentUnauthorized_SingleRefresh()
    {
        var api = new FakeApi { ValidToken = "fresh" };
        var gate = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokens = new FakeTokens { Handler = _ => gate.Task };
        var client = new AuthenticatedClient(api, tokens, "expired");

        var tasks = Enumerable.Range(0, 30).Select(i => Task.Run(() => client.SendAsync("/" + i))).ToArray();

        await TestWait.Until(() => api.Calls.Count == 30);
        await TestWait.Until(() => tokens.Calls == 1);
        await Task.Delay(50);
        gate.SetResult("fresh");

        var responses = await Task.WhenAll(tasks);
        Assert.All(responses, r => Assert.Equal(200, r.StatusCode));
        Assert.Equal(1, tokens.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task LateUnauthorized_WithOldToken_DoesNotRefreshAgain()
    {
        var api = new FakeApi { ValidToken = "fresh" };
        var tokens = new FakeTokens { Handler = _ => Task.FromResult("fresh") };

        // Транспорт, который задерживает первый ответ 401 со старым токеном.
        var slow = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var transport = new DelegatingTransport(async (path, token, ct) =>
        {
            if (path == "/slow" && token == "expired") await slow.Task;
            return await api.Send(path, token, ct);
        });
        var client = new AuthenticatedClient(transport, tokens, "expired");

        var late = client.SendAsync("/slow");
        Assert.Equal(200, (await client.SendAsync("/fast")).StatusCode);
        Assert.Equal(1, tokens.Calls);

        slow.SetResult();
        Assert.Equal(200, (await late).StatusCode);
        Assert.Equal(1, tokens.Calls);
    }

    private sealed class DelegatingTransport(Func<string, string, CancellationToken, Task<ApiResponse>> send) : IApiTransport
    {
        public Task<ApiResponse> Send(string path, string accessToken, CancellationToken cancellationToken) =>
            send(path, accessToken, cancellationToken);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SynchronousRefresh_IsNotStuck()
    {
        // Refresh возвращает готовую задачу. Второе истечение токена должно снова вызвать Refresh.
        var api = new FakeApi();
        var tokens = new FakeTokens(api);
        var client = new AuthenticatedClient(api, tokens, "expired");

        Assert.Equal(200, (await client.SendAsync("/a")).StatusCode);
        Assert.Equal(1, tokens.Calls);

        api.ValidToken = "rotated-by-server";
        tokens.Handler = n => { api.ValidToken = "t" + (n + 1); return Task.FromResult("t" + (n + 1)); };

        Assert.Equal(200, (await client.SendAsync("/b")).StatusCode);
        Assert.Equal(2, tokens.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RefreshFailure_PropagatesToAllWaiters_NotCached()
    {
        var api = new FakeApi { ValidToken = "fresh" };
        var gate = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokens = new FakeTokens { Handler = n => n == 1 ? gate.Task : Task.FromResult("fresh") };
        var client = new AuthenticatedClient(api, tokens, "expired");

        var tasks = Enumerable.Range(0, 5).Select(i => Task.Run(() => client.SendAsync("/" + i))).ToArray();
        await TestWait.Until(() => tokens.Calls == 1 && api.Calls.Count == 5);
        await Task.Delay(50);
        gate.SetException(new HttpRequestException("auth down"));

        foreach (var task in tasks)
            await Assert.ThrowsAsync<HttpRequestException>(() => task);
        Assert.Equal(1, tokens.Calls);

        Assert.Equal(200, (await client.SendAsync("/again")).StatusCode);
        Assert.Equal(2, tokens.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Refresh_RunsWithoutCallerToken()
    {
        var api = new FakeApi { ValidToken = "fresh" };
        var tokens = new FakeTokens { Handler = _ => Task.FromResult("fresh") };
        using var cts = new CancellationTokenSource();
        var client = new AuthenticatedClient(api, tokens, "expired");

        await client.SendAsync("/a", cts.Token);

        Assert.False(tokens.LastToken.CanBeCanceled);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CallerCancelsWhileWaitingRefresh_OthersStillGetResult()
    {
        var api = new FakeApi { ValidToken = "fresh" };
        var gate = new TaskCompletionSource<string>(TaskCreationOptions.RunContinuationsAsynchronously);
        var tokens = new FakeTokens { Handler = _ => gate.Task };
        var client = new AuthenticatedClient(api, tokens, "expired");
        using var cts = new CancellationTokenSource();

        var cancelled = client.SendAsync("/a", cts.Token);
        var other = client.SendAsync("/b");
        await TestWait.Until(() => tokens.Calls == 1 && api.Calls.Count == 2);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled).WaitAsync(TestWait.Short);

        gate.SetResult("fresh");
        Assert.Equal(200, (await other).StatusCode);
        Assert.Equal(1, tokens.Calls);
    }
}
