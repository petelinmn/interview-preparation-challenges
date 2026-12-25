using System.Net;
using System.Net.Http.Json;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Shop.BuildingBlocks.Messaging;
using Shop.Catalog.Data;
using Shop.Catalog.Features;
using Shop.Contracts.Catalog;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Catalog;

public class CatalogTests(CatalogFixture f) : IClassFixture<CatalogFixture>
{
    private HttpClient Anonymous => f.Catalog.CreateClient();

    private HttpClient Admin => f.Catalog.CreateClient().WithToken(TestTokens.Admin());

    private async Task<ProductDto> CreateProductAsync(int stock = 10, decimal price = 19.99m)
    {
        var sku = "SKU-" + Guid.NewGuid().ToString("N")[..10];
        var response = await Admin.PostAsJsonAsync("/products", new CreateProductRequest(sku, "Чайник " + sku, "описание", price, stock));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ProductDto>())!;
    }

    private async Task<ProductDto> GetAsync(Guid id) => (await Anonymous.GetFromJsonAsync<ProductDto>($"/products/{id}"))!;

    private async Task<T> InDb<T>(Func<CatalogDb, Task<T>> action)
    {
        await using var scope = f.Catalog.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<CatalogDb>());
    }

    // ---- REST ----------------------------------------------------------------------------------------------

    [Fact]
    public async Task Create_RequiresAdmin()
    {
        var body = new CreateProductRequest("X-1", "x", null, 1m, 1);

        Assert.Equal(HttpStatusCode.Unauthorized, (await Anonymous.PostAsJsonAsync("/products", body)).StatusCode);
        var asUser = f.Catalog.CreateClient().WithToken(TestTokens.User());
        Assert.Equal(HttpStatusCode.Forbidden, (await asUser.PostAsJsonAsync("/products", body)).StatusCode);
    }

    [Fact]
    public async Task Create_ValidatesInput()
    {
        var response = await Admin.PostAsJsonAsync("/products", new CreateProductRequest("", "", null, -5m, -1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("sku", body);
        Assert.Contains("price", body);
    }

    [Fact]
    public async Task Create_DuplicateSku_IsConflict_AndPublishesNothingExtra()
    {
        var first = await CreateProductAsync();
        var duplicate = await Admin.PostAsJsonAsync("/products", new CreateProductRequest(first.Sku, "другой", null, 5m, 1));

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        var events = await InDb(db => db.Set<OutboxMessage>().Where(m => m.Type == "ProductChanged").ToListAsync());
        Assert.Equal(1, events.Count(m => m.Payload.Contains(first.Sku)));   // откатилась вся транзакция, включая запись в outbox
    }

    [Fact]
    public async Task Get_UnknownProduct_Is404() =>
        Assert.Equal(HttpStatusCode.NotFound, (await Anonymous.GetAsync($"/products/{Guid.NewGuid()}")).StatusCode);

    [Fact]
    public async Task List_IsPaged()
    {
        for (var i = 0; i < 3; i++)
            await CreateProductAsync();

        var page = await Anonymous.GetFromJsonAsync<ProductPage>("/products?skip=0&take=2");

        Assert.Equal(2, page!.Items.Count);
        Assert.True(page.Total >= 3);
    }

    [Fact]
    public async Task Get_IsCachedInRedis_AndInvalidatedByUpdate()
    {
        var created = await CreateProductAsync(price: 10m);
        var redis = f.Catalog.Service<IConnectionMultiplexer>().GetDatabase();
        var key = f.Infra.Prefix + ProductCache.Key(created.Id);
        Assert.False(await redis.KeyExistsAsync(key));

        await GetAsync(created.Id);
        Assert.True(await redis.KeyExistsAsync(key));
        Assert.True((await redis.KeyTimeToLiveAsync(key))!.Value <= ProductCache.Ttl);

        var put = await Admin.PutAsJsonAsync($"/products/{created.Id}", new UpdateProductRequest("Новое имя", null, 12.5m, 10));
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        Assert.False(await redis.KeyExistsAsync(key));
        var fresh = await GetAsync(created.Id);
        Assert.Equal(12.5m, fresh.Price);
        Assert.Equal("Новое имя", fresh.Name);
    }

    [Fact]
    public async Task Update_CannotDropStockBelowReserved()
    {
        var p = await CreateProductAsync(stock: 5);
        var orderId = Guid.NewGuid();
        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 4, 1000)]));
        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == orderId);

        var response = await Admin.PutAsJsonAsync($"/products/{p.Id}", new UpdateProductRequest("n", null, 1m, 3));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Health_LiveAndReady()
    {
        Assert.Equal(HttpStatusCode.OK, (await Anonymous.GetAsync("/health/live")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Anonymous.GetAsync("/health/ready")).StatusCode);
    }

    // ---- Kafka ---------------------------------------------------------------------------------------------

    [Fact]
    public async Task Create_PublishesProductChanged_ToKafka_KeyedByProductId()
    {
        var p = await CreateProductAsync(stock: 7, price: 3.5m);

        var record = await f.Kafka.WaitAsync(Topics.ProductEvents, r => r.Key == p.Id.ToString());

        var evt = record.As<ProductChanged>();
        Assert.Equal("ProductChanged", record.Type);
        Assert.Equal(350, evt.PriceCents);
        Assert.Equal(7, evt.Available);
        Assert.Equal(1, evt.Version);
    }

    // ---- saga: резерв, отказ, идемпотентность, компенсация -------------------------------------------

    [Fact]
    public async Task ReserveStock_Reserves_AndPublishesStockReserved_AndNewAvailability()
    {
        var p = await CreateProductAsync(stock: 10);
        var orderId = Guid.NewGuid();

        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 3, 1999)]));

        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == orderId);
        Assert.Equal(7, (await GetAsync(p.Id)).Available);   // кэш инвалидирован, цифра свежая
        var changed = await f.Kafka.WaitAsync(Topics.ProductEvents, r => r.Key == p.Id.ToString() && r.As<ProductChanged>().Available == 7);
        Assert.Equal(2, changed.As<ProductChanged>().Version);
    }

    [Fact]
    public async Task ReserveStock_Insufficient_IsRejected_WithoutChanges()
    {
        var p = await CreateProductAsync(stock: 2);
        var orderId = Guid.NewGuid();

        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 3, 100)]));

        var rejected = await f.Rabbit.WaitAsync<StockRejected>(m => m.OrderId == orderId);
        Assert.Contains("Недостаточно", rejected.Reason);
        Assert.Equal(2, (await GetAsync(p.Id)).Available);
    }

    [Fact]
    public async Task ReserveStock_UnknownProduct_IsRejected()
    {
        var orderId = Guid.NewGuid();
        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(Guid.NewGuid(), 1, 100)]));

        var rejected = await f.Rabbit.WaitAsync<StockRejected>(m => m.OrderId == orderId);

        Assert.Contains("не найден", rejected.Reason);
    }

    [Fact]
    public async Task ReserveStock_DuplicateLinesOfOneProduct_AreCheckedTogether()
    {
        var p = await CreateProductAsync(stock: 5);
        var orderId = Guid.NewGuid();

        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 3, 100), new OrderLine(p.Id, 3, 100)]));

        await f.Rabbit.WaitAsync<StockRejected>(m => m.OrderId == orderId);
        Assert.Equal(5, (await GetAsync(p.Id)).Available);
    }

    [Fact]
    public async Task ReserveStock_PartialFailure_ReservesNothing()
    {
        var plenty = await CreateProductAsync(stock: 10);
        var scarce = await CreateProductAsync(stock: 1);
        var orderId = Guid.NewGuid();

        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(plenty.Id, 2, 100), new OrderLine(scarce.Id, 5, 100)]));

        await f.Rabbit.WaitAsync<StockRejected>(m => m.OrderId == orderId);
        Assert.Equal(10, (await GetAsync(plenty.Id)).Available);   // всё или ничего
    }

    [Fact]
    public async Task ReserveStock_RedeliveredMessage_IsProcessedOnce()
    {
        var p = await CreateProductAsync(stock: 10);
        var orderId = Guid.NewGuid();
        var message = new ReserveStock(orderId, [new OrderLine(p.Id, 3, 100)]);

        await f.Rabbit.PublishAsync(message);
        await f.Rabbit.PublishAsync(message);   // то же сообщение (тот же MessageId), как при повторной доставке
        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == orderId);
        // Чтобы убедиться, что повтор обработан (а не просто не дошёл), отправляем следующий заказ и ждём его.
        var next = Guid.NewGuid();
        await f.Rabbit.PublishAsync(new ReserveStock(next, [new OrderLine(p.Id, 1, 100)]));
        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == next);

        Assert.Equal(6, (await GetAsync(p.Id)).Available);   // 10 - 3 - 1, а не 10 - 3 - 3 - 1
        Assert.Single(f.Rabbit.All<StockReserved>(), m => m.OrderId == orderId);
    }

    [Fact]
    public async Task ReserveStock_SameOrderWithNewMessageId_DoesNotReserveTwice()
    {
        var p = await CreateProductAsync(stock: 10);
        var orderId = Guid.NewGuid();

        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 3, 100)]));
        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == orderId);
        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 3, 100)]));
        await Eventually.ConditionAsync(() => Task.FromResult(f.Rabbit.All<StockReserved>().Count(m => m.OrderId == orderId) == 2),
            "повторный ответ StockReserved");

        Assert.Equal(7, (await GetAsync(p.Id)).Available);
    }

    [Fact]
    public async Task ReserveStock_Concurrent_NeverOversells()
    {
        var p = await CreateProductAsync(stock: 5);
        var orders = Enumerable.Range(0, 20).Select(_ => Guid.NewGuid()).ToList();

        await Task.WhenAll(orders.Select(o => f.Rabbit.PublishAsync(new ReserveStock(o, [new OrderLine(p.Id, 1, 100)]))));
        await Eventually.ConditionAsync(() => Task.FromResult(
            orders.Count(o => f.Rabbit.All<StockReserved>().Any(m => m.OrderId == o)) +
            orders.Count(o => f.Rabbit.All<StockRejected>().Any(m => m.OrderId == o)) == 20), "ответы на все 20 заказов");

        Assert.Equal(5, orders.Count(o => f.Rabbit.All<StockReserved>().Any(m => m.OrderId == o)));
        Assert.Equal(15, orders.Count(o => f.Rabbit.All<StockRejected>().Any(m => m.OrderId == o)));
        var stored = await InDb(db => db.Products.AsNoTracking().SingleAsync(x => x.Id == p.Id));
        Assert.Equal(5, stored.Reserved);
        Assert.Equal(0, stored.Available);
    }

    [Fact]
    public async Task ReleaseStock_ReturnsReservation_AndIsIdempotent()
    {
        var p = await CreateProductAsync(stock: 10);
        var orderId = Guid.NewGuid();
        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 4, 100)]));
        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == orderId);

        await f.Rabbit.PublishAsync(new ReleaseStock(orderId));
        await f.Rabbit.PublishAsync(new ReleaseStock(orderId));   // второй релиз (другой MessageId) не должен вернуть остаток дважды

        await Eventually.ConditionAsync(async () => (await GetAsync(p.Id)).Available == 10, "резерв снят");
        await Task.Delay(300);
        Assert.Equal(10, (await GetAsync(p.Id)).Available);
        Assert.Equal(0, await InDb(db => db.Reservations.CountAsync(r => r.OrderId == orderId)));
    }

    [Fact]
    public async Task OrderConfirmed_CommitsReservation_IntoStock()
    {
        var p = await CreateProductAsync(stock: 10);
        var orderId = Guid.NewGuid();
        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 4, 100)]));
        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == orderId);

        await f.Rabbit.PublishAsync(new OrderConfirmed(orderId, Guid.NewGuid(), 400));

        await Eventually.ConditionAsync(async () =>
            (await InDb(db => db.Products.AsNoTracking().SingleAsync(x => x.Id == p.Id))) is { Stock: 6, Reserved: 0 },
            "резерв списан со склада");
        Assert.Equal(6, (await GetAsync(p.Id)).Available);
    }

    // ---- gRPC ----------------------------------------------------------------------------------------------

    private CatalogGrpc.CatalogGrpcClient GrpcClient() =>
        new(GrpcChannel.ForAddress(f.Catalog.Server.BaseAddress, new GrpcChannelOptions { HttpClient = f.Catalog.CreateClient() }));

    [Fact]
    public async Task Grpc_GetProducts_ReturnsPriceInCents_AndIgnoresMissing()
    {
        var p = await CreateProductAsync(stock: 4, price: 12.34m);
        var request = new GetProductsRequest();
        request.Ids.AddRange([p.Id.ToString(), Guid.NewGuid().ToString()]);

        var reply = await GrpcClient().GetProductsAsync(request);

        var info = Assert.Single(reply.Products);
        Assert.Equal(1234, info.PriceCents);
        Assert.Equal(4, info.Available);
        Assert.Equal(p.Sku, info.Sku);
    }

    [Fact]
    public async Task Grpc_GetProducts_ReflectsReservationsImmediately()
    {
        var p = await CreateProductAsync(stock: 4);
        var orderId = Guid.NewGuid();
        await f.Rabbit.PublishAsync(new ReserveStock(orderId, [new OrderLine(p.Id, 3, 100)]));
        await f.Rabbit.WaitAsync<StockReserved>(m => m.OrderId == orderId);
        var request = new GetProductsRequest();
        request.Ids.Add(p.Id.ToString());

        var reply = await GrpcClient().GetProductsAsync(request);

        Assert.Equal(1, reply.Products[0].Available);
    }

    [Fact]
    public async Task Grpc_BadId_IsInvalidArgument()
    {
        var request = new GetProductsRequest();
        request.Ids.Add("not-a-guid");

        var e = await Assert.ThrowsAsync<RpcException>(async () => await GrpcClient().GetProductsAsync(request));

        Assert.Equal(StatusCode.InvalidArgument, e.StatusCode);
    }

    [Fact]
    public async Task Grpc_TooManyIds_IsInvalidArgument()
    {
        var request = new GetProductsRequest();
        request.Ids.AddRange(Enumerable.Range(0, CatalogGrpcService.MaxIds + 1).Select(_ => Guid.NewGuid().ToString()));

        var e = await Assert.ThrowsAsync<RpcException>(async () => await GrpcClient().GetProductsAsync(request));

        Assert.Equal(StatusCode.InvalidArgument, e.StatusCode);
    }
}
