using Shop.Contracts.Messages;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Shop.Basket;
using Shop.BuildingBlocks.Messaging;
using Shop.Catalog;
using Shop.Contracts.Basket;
using Shop.Contracts.Catalog;
using Shop.IntegrationTests.Infrastructure;
using Shop.Notification;
using Shop.Ordering;
using Shop.Payment;
using Shop.Payment.Features;
using Shop.PaymentGateway.Mock;

namespace Shop.IntegrationTests.Saga;

/// <summary>Все сервисы магазина вместе: каталог, корзина, заказы, оплата (с моком шлюза), уведомления — настоящие брокеры и базы.</summary>
public sealed class SagaFixture : IAsyncLifetime
{
    public ShopInfra Infra { get; } = new();
    public ServiceFactory<CatalogApi> Catalog { get; private set; } = null!;
    public ServiceFactory<BasketApi> Basket { get; private set; } = null!;
    public ServiceFactory<OrderingApi> Ordering { get; private set; } = null!;
    public ServiceFactory<PaymentApi> Payment { get; private set; } = null!;
    public ServiceFactory<NotificationApi> Notification { get; private set; } = null!;
    public WebApplicationFactory<MockApi> Gateway { get; private set; } = null!;
    public KafkaProbe Kafka { get; private set; } = null!;
    public RabbitProbe Rabbit { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Infra.InitializeAsync();
        Rabbit = await RabbitProbe.StartAsync(Infra, typeof(RefundPaymentMarker));
        Kafka = new KafkaProbe(Infra, Topics.OrderEvents, Topics.ProductEvents);
        Gateway = new WebApplicationFactory<MockApi>().WithWebHostBuilder(b => b.UseSetting("Chaos:LatencyMs", "0")
            .UseSetting("Chaos:JitterMs", "0").UseSetting("Chaos:FailureRate", "0").UseSetting("Chaos:TimeoutRate", "0"));
        _ = Gateway.Server;

        Catalog = new ServiceFactory<CatalogApi>(Infra, "catalog");
        _ = Catalog.Server;
        Basket = new ServiceFactory<BasketApi>(Infra, "basket", configureServices: s =>
            s.AddGrpcClient<CatalogGrpc.CatalogGrpcClient>(o => o.Address = new Uri("http://catalog"))
                .ConfigurePrimaryHttpMessageHandler(() => Catalog.Server.CreateHandler()));
        _ = Basket.Server;
        Ordering = new ServiceFactory<OrderingApi>(Infra, "ordering",
            new Dictionary<string, string?> { ["Sweeper:IntervalSeconds"] = "3600" },
            s =>
            {
                s.AddGrpcClient<CatalogGrpc.CatalogGrpcClient>(o => o.Address = new Uri("http://catalog"))
                    .ConfigurePrimaryHttpMessageHandler(() => Catalog.Server.CreateHandler());
                s.AddGrpcClient<BasketGrpc.BasketGrpcClient>(o => o.Address = new Uri("http://basket"))
                    .ConfigurePrimaryHttpMessageHandler(() => Basket.Server.CreateHandler());
            });
        _ = Ordering.Server;
        Payment = new ServiceFactory<PaymentApi>(Infra, "payment", new Dictionary<string, string?>
        {
            ["Gateway:AttemptTimeoutMs"] = "4000", ["Gateway:MaxRetries"] = "1", ["Gateway:RetryDelayMs"] = "50",
            ["Gateway:BreakerMinThroughput"] = "1000", ["Gateway:TotalTimeoutMs"] = "12000",
        }, s => s.AddHttpClient<IPaymentGateway, HttpPaymentGateway>().ConfigurePrimaryHttpMessageHandler(() => Gateway.Server.CreateHandler()));
        _ = Payment.Server;
        Notification = new ServiceFactory<NotificationApi>(Infra, "notification");
        _ = Notification.Server;

        foreach (var q in new[] { "catalog", "ordering", "payment", "notification" })
            await Rabbit.WaitForConsumerAsync(Infra.Prefix + q);
    }

    /// <summary>Пустой тип: пробе нужен хотя бы один ключ привязки, чтобы создать очередь.</summary>
    private sealed record RefundPaymentMarker : Shop.Contracts.Messages.Message;

    public async Task DisposeAsync()
    {
        Kafka.Dispose();
        await Rabbit.DisposeAsync();
        await Notification.DisposeAsync();
        await Payment.DisposeAsync();
        await Ordering.DisposeAsync();
        await Basket.DisposeAsync();
        await Catalog.DisposeAsync();
        await Gateway.DisposeAsync();
        await Infra.DisposeAsync();
    }
}
