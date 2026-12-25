using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;
using Shop.Search.Features;
using Xunit;

namespace Shop.IntegrationTests.Search;

public class SearchTests(SearchFixture f) : IClassFixture<SearchFixture>
{
    private static ProductChanged Product(string name, long cents, int available = 5, long version = 1, Guid? id = null, string? desc = null) =>
        new(id ?? Guid.NewGuid(), "SKU-" + Guid.NewGuid().ToString("N")[..6], name, desc ?? "", cents, available, version);

    private HttpClient Http() => f.Search.CreateClient();

    private async Task<SearchEndpoints.ProductPage> FindAsync(string query) =>
        (await Http().GetFromJsonAsync<SearchEndpoints.ProductPage>("/search/products" + query, new JsonSerializerOptions(JsonSerializerDefaults.Web)))!;

    private async Task<SearchEndpoints.ProductPage> WaitForAsync(string query, Func<SearchEndpoints.ProductPage, bool> ok, string what) =>
        await Eventually.WaitAsync(async () =>
        {
            var page = await FindAsync(query);
            return ok(page) ? page : null;
        }, what);

    [Fact]
    public async Task ProductEvent_AppearsInSearch()
    {
        var word = "ультрабук" + Guid.NewGuid().ToString("N")[..6];
        await f.PublishAsync(Product(word, 99_900, desc: "лёгкий и быстрый"));

        var page = await WaitForAsync("?q=" + word, p => p.Total == 1, "товар в поиске");

        Assert.Equal(word, page.Items[0].Name);
        Assert.Equal(999m, page.Items[0].Price);
    }

    [Fact]
    public async Task Search_ToleratesTypos_AndMatchesPrefixes()
    {
        var word = "клавиатура" + Guid.NewGuid().ToString("N")[..4];
        await f.PublishAsync(Product(word, 1000));
        await WaitForAsync("?q=" + word, p => p.Total == 1, "товар в поиске");

        Assert.Equal(1, (await FindAsync("?q=" + word[..6])).Total);                                      // префикс
        Assert.Equal(1, (await FindAsync("?q=" + word.Replace("клавиатура", "клавиатра"))).Total);      // опечатка
    }

    [Fact]
    public async Task PriceFilter_StockFilter_AndSorting()
    {
        var tag = "фильтр" + Guid.NewGuid().ToString("N")[..6];
        await f.PublishAsync(Product(tag + " дешёвый", 1_000));
        await f.PublishAsync(Product(tag + " средний", 5_000));
        await f.PublishAsync(Product(tag + " дорогой", 9_000));
        await f.PublishAsync(Product(tag + " нет", 3_000, available: 0));
        await WaitForAsync("?q=" + tag, p => p.Total == 4, "четыре товара");

        var range = await FindAsync($"?q={tag}&minPrice=20&maxPrice=60");
        Assert.Equal([30m, 50m], range.Items.Select(i => i.Price).Order());

        var inStock = await FindAsync($"?q={tag}&inStock=true");
        Assert.Equal(3, inStock.Total);

        var desc = await FindAsync($"?q={tag}&sort=price_desc");
        Assert.Equal([90m, 50m, 30m, 10m], desc.Items.Select(i => i.Price));
    }

    [Fact]
    public async Task Paging_ReturnsDisjointPages_WithStableOrder()
    {
        var tag = "страница" + Guid.NewGuid().ToString("N")[..6];
        for (var i = 0; i < 5; i++)
            await f.PublishAsync(Product($"{tag} {i}", 1000 + i));
        await WaitForAsync("?q=" + tag, p => p.Total == 5, "пять товаров");

        var first = await FindAsync($"?q={tag}&sort=price_asc&skip=0&take=3");
        var second = await FindAsync($"?q={tag}&sort=price_asc&skip=3&take=3");

        Assert.Equal(3, first.Items.Count);
        Assert.Equal(2, second.Items.Count);
        Assert.Empty(first.Items.Select(i => i.ProductId).Intersect(second.Items.Select(i => i.ProductId)));
        Assert.Equal(5, first.Total);
    }

    [Fact]
    public async Task NewerVersion_Replaces_StaleVersion_IsIgnored()
    {
        var id = Guid.NewGuid();
        var tag = "версия" + Guid.NewGuid().ToString("N")[..6];
        await f.PublishAsync(Product(tag, 1000, version: 5, id: id));
        await WaitForAsync("?q=" + tag, p => p.Total == 1, "v5");

        await f.PublishAsync(Product(tag, 7000, version: 3, id: id));   // опоздавшее старое событие
        await f.PublishAsync(Product(tag, 2000, version: 6, id: id));   // новое событие: служит маркером, что старое уже разобрано

        var page = await WaitForAsync("?q=" + tag, p => p.Items.Count == 1 && p.Items[0].Price == 20m, "v6 применена");
        Assert.Equal(20m, page.Items[0].Price);   // цена v3 (70) не откатила документ
    }

    [Fact]
    public async Task SameEvent_Twice_IsIdempotent()
    {
        var tag = "дубль" + Guid.NewGuid().ToString("N")[..6];
        var e = Product(tag, 1000);
        await f.PublishAsync(e);
        await f.PublishAsync(e);
        await f.PublishAsync(Product(tag + " маркер", 1000));
        await WaitForAsync("?q=" + tag, p => p.Total == 2, "оба товара");
        Assert.Equal(2, (await FindAsync("?q=" + tag)).Total);
    }

    [Fact]
    public async Task Orders_AreVisibleOnlyToTheirOwner_AndRequireLogin()
    {
        var alice = Guid.NewGuid();
        var bob = Guid.NewGuid();
        var mine = Guid.NewGuid();
        await f.PublishAsync(new OrderStatusChanged(mine, alice, "Confirmed", 5000, [new OrderLine(Guid.NewGuid(), 1, 5000)], 3));
        await f.PublishAsync(new OrderStatusChanged(Guid.NewGuid(), bob, "Confirmed", 1000, [], 2));

        HttpClient As(Guid user) => f.Search.CreateClient().WithToken(TestTokens.User(user));
        async Task<JsonElement> Orders(Guid user, string query = "") =>
            JsonDocument.Parse(await As(user).GetStringAsync("/search/orders" + query)).RootElement;

        await Eventually.ConditionAsync(async () => (await Orders(alice)).GetProperty("total").GetInt64() == 1, "заказ Алисы");
        var page = await Orders(alice);
        Assert.Equal(mine, page.GetProperty("items")[0].GetProperty("orderId").GetGuid());

        Assert.Equal(0, (await Orders(alice, "?status=Failed")).GetProperty("total").GetInt64());
        Assert.Equal(HttpStatusCode.Unauthorized, (await Http().GetAsync("/search/orders")).StatusCode);
    }

    [Fact]
    public async Task OrderStatusProgress_UpdatesSameDocument()
    {
        var user = Guid.NewGuid();
        var id = Guid.NewGuid();
        await f.PublishAsync(new OrderStatusChanged(id, user, "Pending", 1000, [], 1));
        await f.PublishAsync(new OrderStatusChanged(id, user, "Confirmed", 1000, [], 4));

        var http = f.Search.CreateClient().WithToken(TestTokens.User(user));
        await Eventually.ConditionAsync(async () =>
            JsonDocument.Parse(await http.GetStringAsync("/search/orders?status=Confirmed")).RootElement.GetProperty("total").GetInt64() == 1,
            "статус обновился");
        Assert.Equal(1, JsonDocument.Parse(await http.GetStringAsync("/search/orders")).RootElement.GetProperty("total").GetInt64());
    }

    [Fact]
    public async Task InvalidPriceRange_Is400() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Http().GetAsync("/search/products?minPrice=50&maxPrice=10")).StatusCode);

    [Fact]
    public async Task Index_CanBeRebuiltFromKafka_ByNewConsumerGroup()
    {
        var tag = "история" + Guid.NewGuid().ToString("N")[..6];
        await f.PublishAsync(Product(tag, 1000));
        await WaitForAsync("?q=" + tag, p => p.Total == 1, "товар проиндексирован");

        // Индекс - производные данные: удаляем его целиком...
        using var os = new HttpClient { BaseAddress = new Uri(ShopInfra.OpenSearchUrl) };
        (await os.DeleteAsync("/" + f.OpenSearch.ProductsIndex)).EnsureSuccessStatusCode();
        await using var rebuilt = f.Start("search-rebuild");
        _ = rebuilt.Server;

        // ...и новая группа читает Kafka с начала и воссоздаёт его.
        var page = await Eventually.WaitAsync(async () =>
        {
            var p = await rebuilt.CreateClient().GetFromJsonAsync<SearchEndpoints.ProductPage>("/search/products?q=" + tag, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            return p is { Total: 1 } ? p : null;
        }, "индекс перестроен", timeoutSeconds: 60);
        Assert.Equal(tag, page.Items[0].Name);
    }

    [Fact]
    public async Task Health_ReportsOpenSearch() =>
        Assert.Equal(HttpStatusCode.OK, (await Http().GetAsync("/health/ready")).StatusCode);
}
