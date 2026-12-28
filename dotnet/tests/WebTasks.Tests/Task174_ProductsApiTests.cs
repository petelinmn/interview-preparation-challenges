using Microsoft.AspNetCore.TestHost;
using WebTasks.Task174_MinimalApi;

namespace WebTasks.Tests;

public class Task174_ProductsApiTests
{
    private const int TimeoutMs = 10_000;

    private static Task<WebApplication> Start() => TestApp.StartAsync(
        app => app.MapProducts(), services => services.AddSingleton<ProductStore>());

    [Fact(Timeout = TimeoutMs)]
    public async Task Создание_чтение_удаление()
    {
        await using var app = await Start();
        var client = app.GetTestClient();

        var created = await client.PostAsJsonAsync("/products", new NewProduct("Чай", 10));
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var product = await created.Content.ReadFromJsonAsync<Product>();
        Assert.Equal($"/products/{product!.Id}", created.Headers.Location?.ToString());

        Assert.Equal(product, await client.GetFromJsonAsync<Product>(created.Headers.Location));
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(created.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync(created.Headers.Location)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync(created.Headers.Location)).StatusCode);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Валидация()
    {
        await using var app = await Start();

        var response = await app.GetTestClient().PostAsJsonAsync("/products", new NewProduct(" ", 0));
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("\"name\"", body);
        Assert.Contains("\"price\"", body);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Дубликат_имени()
    {
        await using var app = await Start();
        var client = app.GetTestClient();

        var responses = await Task.WhenAll(Enumerable.Range(0, 20)
            .Select(i => client.PostAsJsonAsync("/products", new NewProduct(i % 2 == 0 ? "tea" : "TEA", 1))));

        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Equal(19, responses.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }
}
