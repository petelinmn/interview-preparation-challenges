using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;
using Shop.Ordering.Data;
using Shop.Ordering.Domain;
using Shop.Ordering.Features;

namespace Shop.IntegrationTests.Ordering;

public class OrderingTests(OrderingFixture f) : IClassFixture<OrderingFixture>
{
    private HttpClient Client(Guid user) => f.Ordering.CreateClient().WithToken(TestTokens.User(user));

    private static OrderDto Parse(HttpResponseMessage r) => r.Content.ReadFromJsonAsync<OrderDto>().GetAwaiter().GetResult()!;

    /// <summary>Пользователь с товаром в корзине.</summary>
    private (Guid User, HttpClient Http, Shop.BuildingBlocks.Clients.CatalogProduct Product) Shopper(int qty = 2, long priceCents = 1000, int available = 10)
    {
        var user = Guid.NewGuid();
        var product = f.Catalog.Add("Товар", priceCents, available);
        f.Basket.Set(user, (product.Id, qty));
        return (user, Client(user), product);
    }

    private async Task<OrderDto> PlaceAsync(HttpClient http, string? key = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/orders");
        if (key is not null)
            request.Headers.Add("Idempotency-Key", key);
        var response = await http.SendAsync(request);
        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        return Parse(response);
    }

    private async Task<OrderDto> WaitStatusAsync(HttpClient http, Guid orderId, string status) =>
        await Eventually.WaitAsync(async () =>
        {
            var o = await http.GetFromJsonAsync<OrderDto>($"/orders/{orderId}");
            return o!.Status == status ? o : null;
        }, $"заказ {orderId} в статусе {status}");

    private async Task<T> InDb<T>(Func<OrderingDb, Task<T>> action)
    {
        await using var scope = f.Ordering.Services.CreateAsyncScope();
        return await action(scope.ServiceProvider.GetRequiredService<OrderingDb>());
    }

    private Task Send(Message m) => f.Rabbit.PublishAsync(m);

    /// <summary>
    /// Команда на списание создана ровно один раз. Источник истины - outbox заказа (в нём видны все созданные команды),
    /// а пробу ждём отдельно: доставка до неё асинхронна и не должна влиять на проверку.
    /// </summary>
    private async Task AssertChargedExactlyOnceAsync(Guid orderId)
    {
        var created = await InDb(async db => (await db.Set<Shop.BuildingBlocks.Messaging.OutboxMessage>()
            .Where(m => m.Type == nameof(ChargePayment)).ToListAsync()).Count(m => m.Payload.Contains(orderId.ToString())));
        Assert.Equal(1, created);
        await Eventually.ConditionAsync(() => Task.FromResult(f.Rabbit.All<ChargePayment>().Any(m => m.OrderId == orderId)),
            "команда ChargePayment дошла до брокера");
    }

    // ---- создание заказа -----------------------------------------------------------------------------------

    [Fact]
    public async Task Place_CreatesPendingOrder_SnapshotsPrices_ClearsBasket_AndStartsSaga()
    {
        var (user, http, product) = Shopper(qty: 3, priceCents: 1250);

        var order = await PlaceAsync(http);

        Assert.Equal("Pending", order.Status);
        Assert.Equal(37.5m, order.Total);
        var item = Assert.Single(order.Items);
        Assert.Equal(12.5m, item.UnitPrice);
        Assert.Equal(product.Name, item.Name);
        Assert.False(f.Basket.Baskets.ContainsKey(user));
        var reserve = await f.Rabbit.WaitAsync<ReserveStock>(m => m.OrderId == order.Id);
        Assert.Equal([new OrderLine(product.Id, 3, 1250)], reserve.Items);
        var evt = await f.Kafka.WaitAsync(Topics.OrderEvents, r => r.Key == order.Id.ToString());
        Assert.Equal("Pending", evt.As<OrderStatusChanged>().Status);
    }

    [Fact]
    public async Task Place_PriceChangeAfterwards_DoesNotAffectOrder()
    {
        var (_, http, product) = Shopper(priceCents: 1000);
        var order = await PlaceAsync(http);

        f.Catalog.Products[product.Id] = product with { PriceCents = 99_999 };

        Assert.Equal(20m, (await http.GetFromJsonAsync<OrderDto>($"/orders/{order.Id}"))!.Total);
    }

    [Fact]
    public async Task Place_EmptyBasket_IsBadRequest() =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Client(Guid.NewGuid()).PostAsync("/orders", null)).StatusCode);

    [Fact]
    public async Task Place_NotEnoughStock_IsConflict_WithDetails()
    {
        var (_, http, _) = Shopper(qty: 5, available: 2);
        var response = await http.PostAsync("/orders", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains("доступно 2", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Place_ProductGone_IsConflict()
    {
        var (_, http, product) = Shopper();
        f.Catalog.Products.TryRemove(product.Id, out _);

        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync("/orders", null)).StatusCode);
    }

    [Fact]
    public async Task Place_WhenCatalogOrBasketIsDown_Is503_AndCreatesNothing()
    {
        var (user, http, _) = Shopper();
        var before = await InDb(db => db.Orders.CountAsync(o => o.UserId == user));

        f.Catalog.Down = true;
        try { Assert.Equal(HttpStatusCode.ServiceUnavailable, (await http.PostAsync("/orders", null)).StatusCode); }
        finally { f.Catalog.Down = false; }

        f.Basket.Down = true;
        try { Assert.Equal(HttpStatusCode.ServiceUnavailable, (await http.PostAsync("/orders", null)).StatusCode); }
        finally { f.Basket.Down = false; }

        Assert.Equal(before, await InDb(db => db.Orders.CountAsync(o => o.UserId == user)));
        Assert.True(f.Basket.Baskets.ContainsKey(user));   // корзина цела
    }

    [Fact]
    public async Task Place_WhenBasketClearFails_OrderIsStillCreated()
    {
        var (user, http, _) = Shopper();
        var order = await PlaceAsync(http);   // очистка прошла штатно...
        Assert.False(f.Basket.Baskets.ContainsKey(user));

        // ...а теперь: корзина «упала» ровно в момент очистки, заказ при этом создаётся.
        var (user2, http2, _) = Shopper();
        var fault = new FaultOnClearBasket(f.Basket);
        using var factory = f.Ordering.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddScoped<Shop.BuildingBlocks.Clients.IBasketClient>(_ => fault)));
        var response = await factory.CreateClient().WithToken(TestTokens.User(user2)).PostAsync("/orders", null);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.True(f.Basket.Baskets.ContainsKey(user2));
        Assert.NotEqual(order.Id, Parse(response).Id);
    }

    private sealed class FaultOnClearBasket(FakeBasket inner) : Shop.BuildingBlocks.Clients.IBasketClient
    {
        public Task<IReadOnlyDictionary<Guid, int>> GetBasketAsync(Guid userId, CancellationToken ct = default) => inner.GetBasketAsync(userId, ct);

        public Task ClearBasketAsync(Guid userId, CancellationToken ct = default) =>
            throw new Shop.BuildingBlocks.Clients.DownstreamUnavailableException("basket", new Exception("упала при очистке"));
    }

    // ---- идемпотентность создания --------------------------------------------------------------------------

    [Fact]
    public async Task IdempotencyKey_RepeatedRequest_ReturnsSameOrder()
    {
        var (user, http, product) = Shopper();
        var key = Guid.NewGuid().ToString();

        var first = await PlaceAsync(http, key);
        f.Basket.Set(user, (product.Id, 1));   // пользователь снова положил товар, но запрос — повтор прежнего
        var second = await PlaceAsync(http, key);

        Assert.Equal(first.Id, second.Id);
        Assert.Equal(1, await InDb(db => db.Orders.CountAsync(o => o.UserId == user)));
    }

    [Fact]
    public async Task IdempotencyKey_ParallelRequests_CreateExactlyOneOrder()
    {
        var (user, http, _) = Shopper();
        var key = Guid.NewGuid().ToString();

        var orders = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => PlaceAsync(http, key)));

        Assert.Single(orders.Select(o => o.Id).Distinct());
        Assert.Equal(1, await InDb(db => db.Orders.CountAsync(o => o.UserId == user)));
        await Task.Delay(500);
        Assert.Single(f.Rabbit.All<ReserveStock>(), m => m.OrderId == orders[0].Id);
    }

    [Fact]
    public async Task IdempotencyKey_IsScopedPerUser()
    {
        var key = Guid.NewGuid().ToString();
        var a = await PlaceAsync(Shopper().Http, key);
        var b = await PlaceAsync(Shopper().Http, key);
        Assert.NotEqual(a.Id, b.Id);
    }

    [Fact]
    public async Task IdempotencyKey_TooLong_IsBadRequest()
    {
        var (_, http, _) = Shopper();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/orders");
        request.Headers.Add("Idempotency-Key", new string('k', 101));
        Assert.Equal(HttpStatusCode.BadRequest, (await http.SendAsync(request)).StatusCode);
    }

    // ---- ответы саги ---------------------------------------------------------------------------------------

    [Fact]
    public async Task StockReserved_MovesOrder_AndRequestsPayment()
    {
        var (_, http, _) = Shopper(qty: 2, priceCents: 1000);
        var order = await PlaceAsync(http);

        await Send(new StockReserved(order.Id));

        await WaitStatusAsync(http, order.Id, "StockReserved");
        var charge = await f.Rabbit.WaitAsync<ChargePayment>(m => m.OrderId == order.Id);
        Assert.Equal(2000, charge.AmountCents);
    }

    [Fact]
    public async Task StockRejected_FailsOrder_AndNotifies()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);

        await Send(new StockRejected(order.Id, "Недостаточно товара"));

        var failed = await WaitStatusAsync(http, order.Id, "Failed");
        Assert.Equal("Недостаточно товара", failed.FailureReason);
        var notice = await f.Rabbit.WaitAsync<OrderFailed>(m => m.OrderId == order.Id);
        Assert.Equal("Недостаточно товара", notice.Reason);
    }

    [Fact]
    public async Task PaymentSucceeded_ConfirmsOrder_AndPublishesOrderConfirmed()
    {
        var (user, http, _) = Shopper(qty: 1, priceCents: 777);
        var order = await PlaceAsync(http);
        await Send(new StockReserved(order.Id));
        await WaitStatusAsync(http, order.Id, "StockReserved");

        await Send(new PaymentSucceeded(order.Id));

        await WaitStatusAsync(http, order.Id, "Confirmed");
        var confirmed = await f.Rabbit.WaitAsync<OrderConfirmed>(m => m.OrderId == order.Id);
        Assert.Equal(777, confirmed.TotalCents);
        Assert.Equal(user, confirmed.UserId);
    }

    [Fact]
    public async Task PaymentFailed_FailsOrder_ReleasesStock_AndNotifies()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await Send(new StockReserved(order.Id));
        await WaitStatusAsync(http, order.Id, "StockReserved");

        await Send(new PaymentFailed(order.Id, "Недостаточно средств"));

        var failed = await WaitStatusAsync(http, order.Id, "Failed");
        Assert.Equal("Недостаточно средств", failed.FailureReason);
        await f.Rabbit.WaitAsync<ReleaseStock>(m => m.OrderId == order.Id);
        await f.Rabbit.WaitAsync<OrderFailed>(m => m.OrderId == order.Id);
    }

    [Fact]
    public async Task StatusEvents_GoToKafka_InVersionOrder()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await Send(new StockReserved(order.Id));
        await WaitStatusAsync(http, order.Id, "StockReserved");
        await Send(new PaymentSucceeded(order.Id));
        await WaitStatusAsync(http, order.Id, "Confirmed");

        await f.Kafka.WaitAsync(Topics.OrderEvents, r => r.Key == order.Id.ToString() && r.As<OrderStatusChanged>().Status == "Confirmed");
        var events = f.Kafka.All(Topics.OrderEvents).Where(r => r.Key == order.Id.ToString()).Select(r => r.As<OrderStatusChanged>()).ToList();

        Assert.Equal(["Pending", "StockReserved", "Confirmed"], events.Select(e => e.Status));
        Assert.Equal([1L, 2L, 3L], events.Select(e => e.Version));
    }

    [Fact]
    public async Task DuplicateMessage_IsAppliedOnce()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        var reserved = new StockReserved(order.Id);

        await Send(reserved);
        await Send(reserved);   // повторная доставка того же сообщения
        await WaitStatusAsync(http, order.Id, "StockReserved");
        await Send(new PaymentSucceeded(order.Id));   // маркер: когда он обработан, повтор уже точно разобран
        await WaitStatusAsync(http, order.Id, "Confirmed");

        await AssertChargedExactlyOnceAsync(order.Id);
    }

    [Fact]
    public async Task SameBusinessEvent_WithNewMessageId_DoesNotChargeTwice()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);

        await Send(new StockReserved(order.Id));
        await Send(new StockReserved(order.Id));   // другой MessageId: защита обеспечивается автоматом состояний
        await WaitStatusAsync(http, order.Id, "StockReserved");
        await Send(new PaymentSucceeded(order.Id));
        await WaitStatusAsync(http, order.Id, "Confirmed");

        await AssertChargedExactlyOnceAsync(order.Id);
    }

    [Fact]
    public async Task LateReservation_ForClosedOrder_IsReleased()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await http.PostAsync($"/orders/{order.Id}/cancel", null);

        await Send(new StockReserved(order.Id));   // резерв «догнал» уже отменённый заказ

        await Eventually.ConditionAsync(() => Task.FromResult(f.Rabbit.All<ReleaseStock>().Count(m => m.OrderId == order.Id) == 2),
            "повторный ReleaseStock для опоздавшего резерва");
        Assert.Equal("Cancelled", (await http.GetFromJsonAsync<OrderDto>($"/orders/{order.Id}"))!.Status);
    }

    [Fact]
    public async Task LatePayment_ForFailedOrder_RequestsRefund()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await Send(new StockRejected(order.Id, "x"));
        await WaitStatusAsync(http, order.Id, "Failed");

        await Send(new PaymentSucceeded(order.Id));

        await f.Rabbit.WaitAsync<RefundPayment>(m => m.OrderId == order.Id);
        Assert.Equal("Failed", (await http.GetFromJsonAsync<OrderDto>($"/orders/{order.Id}"))!.Status);
    }

    [Fact]
    public async Task MessageForUnknownOrder_IsAcknowledged_AndDoesNotBlockQueue()
    {
        await Send(new StockReserved(Guid.NewGuid()));
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);

        await Send(new StockReserved(order.Id));

        await WaitStatusAsync(http, order.Id, "StockReserved");
    }

    // ---- отмена --------------------------------------------------------------------------------------------

    [Fact]
    public async Task Cancel_OpenOrder_ReleasesStock_AndSecondCancelIsConflict()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);

        var response = await http.PostAsync($"/orders/{order.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Cancelled", Parse(response).Status);
        await f.Rabbit.WaitAsync<ReleaseStock>(m => m.OrderId == order.Id);
        await f.Rabbit.WaitAsync<OrderFailed>(m => m.OrderId == order.Id);
        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync($"/orders/{order.Id}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task Cancel_ConfirmedOrder_IsConflict()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await Send(new StockReserved(order.Id));
        await WaitStatusAsync(http, order.Id, "StockReserved");
        await Send(new PaymentSucceeded(order.Id));
        await WaitStatusAsync(http, order.Id, "Confirmed");

        Assert.Equal(HttpStatusCode.Conflict, (await http.PostAsync($"/orders/{order.Id}/cancel", null)).StatusCode);
    }

    [Fact]
    public async Task Cancel_SomeoneElsesOrder_Is404()
    {
        var order = await PlaceAsync(Shopper().Http);
        Assert.Equal(HttpStatusCode.NotFound, (await Client(Guid.NewGuid()).PostAsync($"/orders/{order.Id}/cancel", null)).StatusCode);
    }

    // ---- доступ и список -----------------------------------------------------------------------------------

    [Fact]
    public async Task Orders_RequireAuthentication() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await f.Ordering.CreateClient().GetAsync("/orders")).StatusCode);

    [Fact]
    public async Task OtherUsersOrder_Is404_ButAdminCanSeeIt()
    {
        var order = await PlaceAsync(Shopper().Http);

        Assert.Equal(HttpStatusCode.NotFound, (await Client(Guid.NewGuid()).GetAsync($"/orders/{order.Id}")).StatusCode);
        var admin = f.Ordering.CreateClient().WithToken(TestTokens.Admin());
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync($"/orders/{order.Id}")).StatusCode);
    }

    [Fact]
    public async Task List_ReturnsOnlyOwnOrders_NewestFirst_Paged()
    {
        var user = Guid.NewGuid();
        var http = Client(user);
        var created = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            var p = f.Catalog.Add("p" + i, 100, 10);
            f.Basket.Set(user, (p.Id, 1));
            created.Add((await PlaceAsync(http)).Id);
            f.Time.Advance(TimeSpan.FromSeconds(1));
        }

        await PlaceAsync(Shopper().Http);   // чужой заказ

        var page = (await http.GetFromJsonAsync<OrderPage>("/orders?skip=0&take=2"))!;

        Assert.Equal(3, page.Total);
        Assert.Equal([created[2], created[1]], page.Items.Select(o => o.Id));
    }

    // ---- зависшие заказы -----------------------------------------------------------------------------------

    [Fact]
    public async Task Sweeper_ClosesStuckPendingOrder_AndCompensates()
    {
        var (_, http, _) = Shopper();
        var fresh = await PlaceAsync(http);
        f.Time.Advance(TimeSpan.FromSeconds(30));
        var stuckUser = Shopper();
        var stuck = await PlaceAsync(stuckUser.Http);
        f.Time.Advance(TimeSpan.FromSeconds(40));   // fresh: 70 с, stuck: 40 с (порог Pending 60 с)

        var swept = await f.Ordering.Service<StuckOrderSweeper>().SweepOnceAsync(CancellationToken.None);

        Assert.True(swept >= 1);
        var closed = await http.GetFromJsonAsync<OrderDto>($"/orders/{fresh.Id}");
        Assert.Equal("Failed", closed!.Status);
        Assert.Contains("время", closed.FailureReason);
        await f.Rabbit.WaitAsync<ReleaseStock>(m => m.OrderId == fresh.Id);
        await f.Rabbit.WaitAsync<OrderFailed>(m => m.OrderId == fresh.Id);
        Assert.Equal("Pending", (await stuckUser.Http.GetFromJsonAsync<OrderDto>($"/orders/{stuck.Id}"))!.Status);   // моложе порога
    }

    [Fact]
    public async Task Sweeper_WaitsLongerForPayment_ThanForStockReservation()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await Send(new StockReserved(order.Id));
        await WaitStatusAsync(http, order.Id, "StockReserved");

        f.Time.Advance(TimeSpan.FromSeconds(100));   // больше 60 (Pending), но меньше 120 (StockReserved)
        await f.Ordering.Service<StuckOrderSweeper>().SweepOnceAsync(CancellationToken.None);
        Assert.Equal("StockReserved", (await http.GetFromJsonAsync<OrderDto>($"/orders/{order.Id}"))!.Status);

        f.Time.Advance(TimeSpan.FromSeconds(30));
        await f.Ordering.Service<StuckOrderSweeper>().SweepOnceAsync(CancellationToken.None);
        Assert.Equal("Failed", (await http.GetFromJsonAsync<OrderDto>($"/orders/{order.Id}"))!.Status);
    }

    [Fact]
    public async Task Sweeper_DoesNotTouchFinishedOrders()
    {
        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await Send(new StockReserved(order.Id));
        await WaitStatusAsync(http, order.Id, "StockReserved");
        await Send(new PaymentSucceeded(order.Id));
        await WaitStatusAsync(http, order.Id, "Confirmed");

        f.Time.Advance(TimeSpan.FromHours(1));
        await f.Ordering.Service<StuckOrderSweeper>().SweepOnceAsync(CancellationToken.None);

        Assert.Equal("Confirmed", (await http.GetFromJsonAsync<OrderDto>($"/orders/{order.Id}"))!.Status);
    }

    // ---- отравленное сообщение -----------------------------------------------------------------------------

    [Fact]
    public async Task PoisonMessage_AfterRetries_GoesToDeadLetterQueue_AndQueueKeepsWorking()
    {
        await f.Rabbit.PublishRawAsync(nameof(PaymentSucceeded), "это не JSON");

        await Eventually.ConditionAsync(async () => await f.Rabbit.QueueDepthAsync(f.Infra.Prefix + "ordering.dlq") >= 1,
            "сообщение в dead-letter очереди", timeoutSeconds: 40);

        var (_, http, _) = Shopper();
        var order = await PlaceAsync(http);
        await Send(new StockReserved(order.Id));
        await WaitStatusAsync(http, order.Id, "StockReserved");
    }

    [Fact]
    public async Task Health_IsReady() =>
        Assert.Equal(HttpStatusCode.OK, (await f.Ordering.CreateClient().GetAsync("/health/ready")).StatusCode);
}
