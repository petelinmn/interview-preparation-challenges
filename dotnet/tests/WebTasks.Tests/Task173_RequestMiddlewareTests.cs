using Microsoft.AspNetCore.TestHost;
using WebTasks.Task173_Middleware;

namespace WebTasks.Tests;

public class Task173_RequestMiddlewareTests
{
    private const int TimeoutMs = 10_000;

    private static Task<WebApplication> Start() => TestApp.StartAsync(app =>
    {
        app.UseRequestHandling();
        app.MapGet("/id", (HttpContext context) => context.TraceIdentifier);
        app.MapGet("/missing", string () => throw new NotFoundException("Нет такого"));
        app.MapGet("/bad", string () => throw new ArgumentException("Плохо"));
        app.MapGet("/crash", string () => throw new InvalidOperationException("password=123"));
    });

    [Fact(Timeout = TimeoutMs)]
    public async Task Идентификатор_из_запроса_или_новый()
    {
        await using var app = await Start();
        var client = app.GetTestClient();

        var generated = await client.GetAsync("/id");
        var id = generated.Headers.GetValues("X-Correlation-Id").Single();
        Assert.NotEmpty(id);
        Assert.Equal(id, await generated.Content.ReadAsStringAsync());

        using var request = new HttpRequestMessage(HttpMethod.Get, "/id");
        request.Headers.Add("X-Correlation-Id", "abc");
        Assert.Equal("abc", await (await client.SendAsync(request)).Content.ReadAsStringAsync());
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("/missing", HttpStatusCode.NotFound)]
    [InlineData("/bad", HttpStatusCode.BadRequest)]
    [InlineData("/crash", HttpStatusCode.InternalServerError)]
    public async Task Ошибки_в_ProblemDetails(string path, HttpStatusCode status)
    {
        await using var app = await Start();

        var response = await app.GetTestClient().GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains("title", body);
        Assert.DoesNotContain("password", body);
        Assert.True(response.Headers.Contains("X-Correlation-Id"));
    }
}
