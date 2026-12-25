using System.Net;
using System.Net.Http.Json;
using Grpc.Core;
using Grpc.Net.Client;
using StackExchange.Redis;
using Shop.Basket.Data;
using Shop.Basket.Domain;
using Shop.Basket.Features;
using Shop.Catalog.Features;
using Shop.Contracts.Basket;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Basket;

public class BasketTests(BasketFixture f) : IClassFixture<BasketFixture>
{
    private HttpClient As(Guid userId) => f.Basket.CreateClient().WithToken(TestTokens.User(userId));

    private async Task<ProductDto> CreateProductAsync(int stock = 10, decimal price = 5.50m)
    {
        var admin = f.Catalog.CreateClient().WithToken(TestTokens.Admin());
        var sku = "B-" + Guid.NewGuid().ToString("N")[..10];
        var r = await admin.PostAsJsonAsync("/products", new CreateProductRequest(sku, "Товар " + sku, null, price, stock));
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<ProductDto>())!;
    }

    private static Task<HttpResponseMessage> Put(HttpClient c, Guid productId, int qty) =>
        c.PutAsJsonAsync($"/basket/items/{productId}", new SetQuantityRequest(qty));

    [Fact]
    public async Task RequiresAuthentication() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Basket.CreateClient().GetAsync("/basket")).StatusCode);

    [Fact]
    public async Task NewUser_HasEmptyBasket()
    {
        var view = await As(Guid.NewGuid()).GetFromJsonAsync<BasketView>("/basket");
        Assert.Empty(view!.Lines);
        Assert.Equal(0m, view.Total);
    }

    [Fact]
    public async Task AddItems_ShowsNamesPricesAndTotal()
    {
        var user = As(Guid.NewGuid());
        var a = await CreateProductAsync(price: 5.50m);
        var b = await CreateProductAsync(price: 0.10m);

        Assert.Equal(HttpStatusCode.NoContent, (await Put(user, a.Id, 2)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Put(user, b.Id, 3)).StatusCode);
        var view = (await user.GetFromJsonAsync<BasketView>("/basket"))!;

        Assert.Equal(2, view.Lines.Count);
        Assert.Equal(11.30m, view.Total);   // 2 * 5.50 + 3 * 0.10
        Assert.Equal(a.Name, view.Lines.Single(l => l.ProductId == a.Id).Name);
        Assert.False(view.Degraded);
    }

    [Fact]
    public async Task Put_ReplacesQuantity_NotAdds()
    {
        var user = As(Guid.NewGuid());
        var p = await CreateProductAsync();

        await Put(user, p.Id, 2);
        await Put(user, p.Id, 5);

        Assert.Equal(5, (await user.GetFromJsonAsync<BasketView>("/basket"))!.Lines.Single().Quantity);
    }

    [Fact]
    public async Task ZeroQuantity_RemovesLine()
    {
        var user = As(Guid.NewGuid());
        var p = await CreateProductAsync();
        await Put(user, p.Id, 2);

        await Put(user, p.Id, 0);

        Assert.Empty((await user.GetFromJsonAsync<BasketView>("/basket"))!.Lines);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(100)]
    public async Task InvalidQuantity_IsBadRequest(int qty)
    {
        var p = await CreateProductAsync();
        Assert.Equal(HttpStatusCode.BadRequest, (await Put(As(Guid.NewGuid()), p.Id, qty)).StatusCode);
    }

    [Fact]
    public async Task UnknownProduct_IsNotFound() =>
        Assert.Equal(HttpStatusCode.NotFound, (await Put(As(Guid.NewGuid()), Guid.NewGuid(), 1)).StatusCode);

    [Fact]
    public async Task MoreThanAvailable_IsConflict()
    {
        var p = await CreateProductAsync(stock: 3);
        var r = await Put(As(Guid.NewGuid()), p.Id, 4);
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        Assert.Contains("3", await r.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task DeleteItem_AndClear()
    {
        var user = As(Guid.NewGuid());
        var a = await CreateProductAsync();
        var b = await CreateProductAsync();
        await Put(user, a.Id, 1);
        await Put(user, b.Id, 1);

        await user.DeleteAsync($"/basket/items/{a.Id}");
        Assert.Equal(b.Id, (await user.GetFromJsonAsync<BasketView>("/basket"))!.Lines.Single().ProductId);

        await user.DeleteAsync("/basket");
        Assert.Empty((await user.GetFromJsonAsync<BasketView>("/basket"))!.Lines);
    }

    [Fact]
    public async Task Baskets_AreIsolatedPerUser()
    {
        var p = await CreateProductAsync();
        var alice = As(Guid.NewGuid());
        var bob = As(Guid.NewGuid());

        await Put(alice, p.Id, 4);

        Assert.Empty((await bob.GetFromJsonAsync<BasketView>("/basket"))!.Lines);
    }

    [Fact]
    public async Task Basket_HasTtl_InRedis()
    {
        var userId = Guid.NewGuid();
        var p = await CreateProductAsync();
        await Put(As(userId), p.Id, 1);

        var store = (RedisBasketStore)f.Basket.Service<IBasketStore>();
        var ttl = await f.Basket.Service<IConnectionMultiplexer>().GetDatabase().KeyTimeToLiveAsync(store.Key(userId));

        Assert.NotNull(ttl);
        Assert.InRange(ttl!.Value, TimeSpan.FromDays(6), RedisBasketStore.Ttl);
    }

    [Fact]
    public async Task ProductRemovedFromCatalog_StillDoesNotBreakBasket_ViaMissingLookup()
    {
        // Товар кладём напрямую в хранилище (как будто его потом убрали из каталога): корзина должна его пропустить.
        var userId = Guid.NewGuid();
        await f.Basket.Service<IBasketStore>().SetAsync(userId, Guid.NewGuid(), 2);

        var view = await As(userId).GetFromJsonAsync<BasketView>("/basket");

        Assert.Empty(view!.Lines);
    }

    [Fact]
    public async Task CatalogDown_BasketIsShownWithoutPrices_AndAddingGives503()
    {
        var userId = Guid.NewGuid();
        var p = await CreateProductAsync();
        await Put(As(userId), p.Id, 2);
        var deadCatalogClient = f.BasketWithDeadCatalog.CreateClient().WithToken(TestTokens.User(userId));

        var view = await deadCatalogClient.GetFromJsonAsync<BasketView>("/basket");
        var add = await Put(deadCatalogClient, p.Id, 3);

        Assert.True(view!.Degraded);
        Assert.Equal(2, view.Lines.Single().Quantity);
        Assert.Null(view.Lines.Single().UnitPrice);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, add.StatusCode);
    }

    [Fact]
    public async Task Grpc_GetBasket_AndClear()
    {
        var userId = Guid.NewGuid();
        var p = await CreateProductAsync();
        await Put(As(userId), p.Id, 4);
        var grpc = new BasketGrpc.BasketGrpcClient(GrpcChannel.ForAddress(f.Basket.Server.BaseAddress,
            new GrpcChannelOptions { HttpClient = f.Basket.CreateClient() }));

        var reply = await grpc.GetBasketAsync(new GetBasketRequest { UserId = userId.ToString() });
        Assert.Equal(4, reply.Lines.Single().Quantity);
        Assert.Equal(p.Id.ToString(), reply.Lines.Single().ProductId);

        await grpc.ClearBasketAsync(new ClearBasketRequest { UserId = userId.ToString() });
        Assert.Empty((await grpc.GetBasketAsync(new GetBasketRequest { UserId = userId.ToString() })).Lines);

        var bad = await Assert.ThrowsAsync<RpcException>(async () => await grpc.GetBasketAsync(new GetBasketRequest { UserId = "x" }));
        Assert.Equal(StatusCode.InvalidArgument, bad.StatusCode);
    }

    [Fact]
    public async Task Health_Ready_ChecksRedis() =>
        Assert.Equal(HttpStatusCode.OK, (await f.Basket.CreateClient().GetAsync("/health/ready")).StatusCode);
}
