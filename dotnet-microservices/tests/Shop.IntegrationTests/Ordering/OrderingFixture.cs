using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shop.BuildingBlocks.Clients;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;
using Shop.Ordering;

namespace Shop.IntegrationTests.Ordering;

/// <summary>
/// Ordering «в изоляции»: настоящий сервис, настоящие PostgreSQL/RabbitMQ/Kafka, но соседи (каталог, корзина) подменены,
/// а ответы саги (StockReserved, PaymentSucceeded...) тест присылает сам. Так каждое состояние саги воспроизводится точно.
/// Время управляется FakeTimeProvider.
/// </summary>
public sealed class OrderingFixture : IAsyncLifetime
{
    public ShopInfra Infra { get; } = new();
    public FakeCatalog Catalog { get; } = new();
    public FakeBasket Basket { get; } = new();
    public FakeTimeProvider Time { get; } = new(DateTimeOffset.UtcNow);
    public ServiceFactory<OrderingApi> Ordering { get; private set; } = null!;
    public RabbitProbe Rabbit { get; private set; } = null!;
    public KafkaProbe Kafka { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Infra.InitializeAsync();
        Rabbit = await RabbitProbe.StartAsync(Infra, typeof(ReserveStock), typeof(ChargePayment), typeof(ReleaseStock),
            typeof(OrderConfirmed), typeof(OrderFailed), typeof(RefundPayment));
        Kafka = new KafkaProbe(Infra, Topics.OrderEvents);
        Ordering = new ServiceFactory<OrderingApi>(Infra, "ordering",
            new Dictionary<string, string?> { ["Sweeper:IntervalSeconds"] = "3600" },
            services =>
            {
                services.AddSingleton<TimeProvider>(Time);
                services.AddScoped<ICatalogClient>(_ => Catalog);
                services.AddScoped<IBasketClient>(_ => Basket);
            });
        _ = Ordering.Server;
        await Rabbit.WaitForConsumerAsync(Infra.Prefix + "ordering");
    }

    public async Task DisposeAsync()
    {
        Kafka.Dispose();
        await Rabbit.DisposeAsync();
        await Ordering.DisposeAsync();
        await Infra.DisposeAsync();
    }
}
