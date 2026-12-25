using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Shop.Basket.Domain;
using Shop.Basket.Features;
using Shop.Catalog.Features;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;
using Shop.Notification.Features;
using Shop.Ordering.Features;
using Shop.Payment.Data;
using Shop.Payment.Domain;
using Shop.PaymentGateway.Mock;

namespace Shop.IntegrationTests.Saga;

/// <summary>Сквозные сценарии: сообщения идут через настоящие RabbitMQ и Kafka, данные — через PostgreSQL и Redis.</summary>
public class SagaTests(SagaFixture f) : IClassFixture<SagaFixture>
{
    private async Task<ProductDto> CreateProductAsync(int stock, decimal price)
    {
        var admin = f.Catalog.CreateClient().WithToken(TestTokens.Admin());
        var sku = "S-" + Guid.NewGuid().ToString("N")[..10];
        var r = await admin.PostAsJsonAsync("/products", new CreateProductRequest(sku, "Товар " + sku, null, price, stock));
        r.EnsureSuccessStatusCode();
        return (await r.Content.ReadFromJsonAsync<ProductDto>())!;
    }

    private async Task<int> AvailableAsync(Guid productId) =>
        (await f.Catalog.CreateClient().GetFromJsonAsync<ProductDto>($"/products/{productId}"))!.Available;

    private HttpClient Shopper(Guid user) => f.Basket.CreateClient().WithToken(TestTokens.User(user));

    private async Task AddToBasketAsync(Guid user, Guid productId, int qty) =>
        (await Shopper(user).PutAsJsonAsync($"/basket/items/{productId}", new SetQuantityRequest(qty))).EnsureSuccessStatusCode();

    private async Task<HttpResponseMessage> PlaceRawAsync(Guid user) =>
        await f.Ordering.CreateClient().WithToken(TestTokens.User(user)).PostAsync("/orders", null);

    private async Task<OrderDto> PlaceAsync(Guid user)
    {
        var r = await PlaceRawAsync(user);
        Assert.Equal(HttpStatusCode.Accepted, r.StatusCode);
        return (await r.Content.ReadFromJsonAsync<OrderDto>())!;
    }

    private async Task<OrderDto> WaitStatusAsync(Guid user, Guid orderId, string status, int timeout = 30) =>
        await Eventually.WaitAsync(async () =>
        {
            var o = await f.Ordering.CreateClient().WithToken(TestTokens.User(user)).GetFromJsonAsync<OrderDto>($"/orders/{orderId}");
            return o!.Status == status ? o : null;
        }, $"заказ {orderId} -> {status}", timeout);

    private async Task SetChaosAsync(ChaosSettings settings) =>
        (await f.Gateway.CreateClient().PutAsJsonAsync("/chaos", settings)).EnsureSuccessStatusCode();

    private Task ResetChaosAsync() => f.Gateway.CreateClient().DeleteAsync("/chaos");

    private async Task<PaymentRecord?> PaymentOfAsync(Guid orderId)
    {
        await using var scope = f.Payment.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<PaymentDb>().Payments.AsNoTracking().FirstOrDefaultAsync(p => p.OrderId == orderId);
    }

    private async Task<List<SentNotification>> NotificationsAsync(Guid user) =>
        (await f.Notification.CreateClient().WithToken(TestTokens.User(user)).GetFromJsonAsync<List<SentNotification>>("/notifications"))!;

    // ---- счастливый путь -----------------------------------------------------------------------------------

    [Fact]
    public async Task HappyPath_OrderIsConfirmed_StockCommitted_BasketCleared_UserNotified_EventsPublished()
    {
        await ResetChaosAsync();
        var product = await CreateProductAsync(stock: 10, price: 10m);
        var user = Guid.NewGuid();
        await AddToBasketAsync(user, product.Id, 3);

        var placed = await PlaceAsync(user);
        var order = await WaitStatusAsync(user, placed.Id, "Confirmed");

        Assert.Equal(30m, order.Total);
        await Eventually.ConditionAsync(async () => await AvailableAsync(product.Id) == 7, "остаток списан");
        var stored = await Eventually.WaitAsync(async () =>
        {
            var r = await f.Catalog.CreateClient().GetFromJsonAsync<ProductDto>($"/products/{product.Id}");
            return r!.Available == 7 ? r : null;
        }, "карточка товара обновилась");
        Assert.Equal(7, stored.Available);

        var basket = await Shopper(user).GetFromJsonAsync<BasketView>("/basket");
        Assert.Empty(basket!.Lines);

        var payment = await PaymentOfAsync(order.Id);
        Assert.Equal(PaymentStatus.Succeeded, payment!.Status);
        Assert.Equal(3000, payment.AmountCents);

        var mail = await Eventually.WaitAsync(async () =>
            (await NotificationsAsync(user)).FirstOrDefault(n => n.OrderId == order.Id), "письмо о заказе");
        Assert.Equal("Заказ подтверждён", mail.Subject);

        await f.Kafka.WaitAsync(Topics.OrderEvents, r => r.Key == order.Id.ToString() && r.As<OrderStatusChanged>().Status == "Confirmed");
        var statuses = f.Kafka.All(Topics.OrderEvents).Where(r => r.Key == order.Id.ToString()).Select(r => r.As<OrderStatusChanged>().Status);
        Assert.Equal(["Pending", "StockReserved", "Confirmed"], statuses);
        await f.Kafka.WaitAsync(Topics.ProductEvents, r => r.Key == product.Id.ToString() && r.As<ProductChanged>() is { Available: 7, Version: 3 });
    }

    // ---- отказ оплаты --------------------------------------------------------------------------------------

    [Fact]
    public async Task PaymentDeclined_OrderFails_StockIsReturned_UserIsTold()
    {
        await ResetChaosAsync();
        var product = await CreateProductAsync(stock: 10, price: 6.66m);   // 666 копеек: шлюз всегда отклоняет такую сумму
        var user = Guid.NewGuid();
        await AddToBasketAsync(user, product.Id, 1);

        var placed = await PlaceAsync(user);
        var failed = await WaitStatusAsync(user, placed.Id, "Failed");

        Assert.Contains("Недостаточно средств", failed.FailureReason);
        await Eventually.ConditionAsync(async () => await AvailableAsync(product.Id) == 10, "резерв снят после отказа оплаты");
        Assert.Equal(PaymentStatus.Declined, (await PaymentOfAsync(placed.Id))!.Status);
        var mail = await Eventually.WaitAsync(async () =>
            (await NotificationsAsync(user)).FirstOrDefault(n => n.OrderId == placed.Id), "письмо об отказе");
        Assert.Equal("Заказ не оформлен", mail.Subject);
    }

    // ---- сбой шлюза и восстановление -----------------------------------------------------------------------

    [Fact]
    public async Task GatewayOutage_FailsOrderGracefully_ReleasesStock_AndSystemRecovers()
    {
        var product = await CreateProductAsync(stock: 10, price: 5m);
        var user = Guid.NewGuid();
        try
        {
            await SetChaosAsync(new ChaosSettings { FailureRate = 1.0 });
            await AddToBasketAsync(user, product.Id, 2);

            var placed = await PlaceAsync(user);
            var failed = await WaitStatusAsync(user, placed.Id, "Failed");

            Assert.Contains("недоступен", failed.FailureReason);
            await Eventually.ConditionAsync(async () => await AvailableAsync(product.Id) == 10, "резерв снят после сбоя шлюза");
        }
        finally
        {
            await ResetChaosAsync();
        }

        await AddToBasketAsync(user, product.Id, 2);
        var next = await PlaceAsync(user);
        await WaitStatusAsync(user, next.Id, "Confirmed");
        await Eventually.ConditionAsync(async () => await AvailableAsync(product.Id) == 8, "после восстановления шлюза остаток списан");
    }

    // ---- гонка за последние единицы товара -----------------------------------------------------------------

    [Fact]
    public async Task ManyBuyers_ForLimitedStock_NeverOversell()
    {
        await ResetChaosAsync();
        var product = await CreateProductAsync(stock: 5, price: 1m);
        var users = Enumerable.Range(0, 12).Select(_ => Guid.NewGuid()).ToList();
        foreach (var u in users)
            await AddToBasketAsync(u, product.Id, 1);

        var responses = await Task.WhenAll(users.Select(async u => (User: u, Response: await PlaceRawAsync(u))));
        var created = new List<(Guid User, OrderDto Order)>();
        foreach (var r in responses.Where(r => r.Response.StatusCode == HttpStatusCode.Accepted))
            created.Add((r.User, (await r.Response.Content.ReadFromJsonAsync<OrderDto>())!));
        Assert.All(responses.Where(r => r.Response.StatusCode != HttpStatusCode.Accepted),
            r => Assert.Equal(HttpStatusCode.Conflict, r.Response.StatusCode));   // отказ уже на этапе проверки корзины

        // Дожидаемся, пока каждый созданный заказ придёт к финальному состоянию.
        foreach (var (user, order) in created)
            await Eventually.WaitAsync(async () =>
            {
                var o = await f.Ordering.CreateClient().WithToken(TestTokens.User(user)).GetFromJsonAsync<OrderDto>($"/orders/{order.Id}");
                return o!.Status is "Confirmed" or "Failed" ? o : null;
            }, $"финал заказа {order.Id}", 45);

        var statuses = new List<string>();
        foreach (var (user, order) in created)
            statuses.Add((await f.Ordering.CreateClient().WithToken(TestTokens.User(user)).GetFromJsonAsync<OrderDto>($"/orders/{order.Id}"))!.Status);
        Assert.Equal(5, statuses.Count(s => s == "Confirmed"));   // ровно столько, сколько было товара
        await Eventually.ConditionAsync(async () => await AvailableAsync(product.Id) == 0, "товар распродан");
        await using var scope = f.Catalog.Services.CreateAsyncScope();
        var row = await scope.ServiceProvider.GetRequiredService<Shop.Catalog.Data.CatalogDb>().Products.AsNoTracking().SingleAsync(p => p.Id == product.Id);
        Assert.Equal(0, row.Stock);
        Assert.Equal(0, row.Reserved);
    }

    // ---- заказ отменили, пока шла оплата -------------------------------------------------------------------

    [Fact]
    public async Task CancelDuringSlowPayment_LateChargeIsRefunded_AndStockReleased()
    {
        var product = await CreateProductAsync(stock: 10, price: 20m);
        var user = Guid.NewGuid();
        try
        {
            await SetChaosAsync(new ChaosSettings { LatencyMs = 1500 });   // платёж проходит медленно: есть окно для отмены
            await AddToBasketAsync(user, product.Id, 2);
            var placed = await PlaceAsync(user);
            await WaitStatusAsync(user, placed.Id, "StockReserved");

            var cancel = await f.Ordering.CreateClient().WithToken(TestTokens.User(user)).PostAsync($"/orders/{placed.Id}/cancel", null);
            Assert.Equal(HttpStatusCode.OK, cancel.StatusCode);

            // Платёж всё же проходит, но заказ уже отменён: деньги должны быть возвращены.
            await Eventually.ConditionAsync(async () => (await PaymentOfAsync(placed.Id))?.Status == PaymentStatus.Refunded,
                "возврат за отменённый заказ", 40);
            await Eventually.ConditionAsync(async () => await AvailableAsync(product.Id) == 10, "резерв снят", 40);
            var final = await f.Ordering.CreateClient().WithToken(TestTokens.User(user)).GetFromJsonAsync<OrderDto>($"/orders/{placed.Id}");
            Assert.Equal("Cancelled", final!.Status);
        }
        finally
        {
            await ResetChaosAsync();
        }
    }

    // ---- идемпотентность шлюза -----------------------------------------------------------------------------

    [Fact]
    public async Task RepeatedChargeCommand_DoesNotChargeTwice()
    {
        await ResetChaosAsync();
        var product = await CreateProductAsync(stock: 10, price: 3m);
        var user = Guid.NewGuid();
        await AddToBasketAsync(user, product.Id, 1);
        var placed = await PlaceAsync(user);
        await WaitStatusAsync(user, placed.Id, "Confirmed");
        var before = await f.Gateway.CreateClient().GetFromJsonAsync<JsonElement>("/stats");

        await using (var probe = await RabbitProbe.StartAsync(f.Infra, typeof(PaymentSucceededMarker)))
            await probe.PublishAsync(new Shop.Contracts.Messages.ChargePayment(placed.Id, 300));   // новое сообщение, тот же заказ
        await Task.Delay(1500);

        var after = await f.Gateway.CreateClient().GetFromJsonAsync<JsonElement>("/stats");
        Assert.Equal(before.GetProperty("charges").GetInt32(), after.GetProperty("charges").GetInt32());
        Assert.Equal(PaymentStatus.Succeeded, (await PaymentOfAsync(placed.Id))!.Status);
    }

    private sealed record PaymentSucceededMarker : Shop.Contracts.Messages.Message;
}
