using Shop.Catalog;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Catalog;

public sealed class CatalogFixture : IAsyncLifetime
{
    public ShopInfra Infra { get; } = new();
    public ServiceFactory<CatalogApi> Catalog { get; private set; } = null!;
    public RabbitProbe Rabbit { get; private set; } = null!;
    public KafkaProbe Kafka { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Infra.InitializeAsync();
        Rabbit = await RabbitProbe.StartAsync(Infra, typeof(StockReserved), typeof(StockRejected));
        Kafka = new KafkaProbe(Infra, Topics.ProductEvents);
        Catalog = new ServiceFactory<CatalogApi>(Infra, "catalog");
        _ = Catalog.Server;   // запускает хост: миграция схемы, outbox, потребитель RabbitMQ
        await Rabbit.WaitForConsumerAsync(Infra.Prefix + "catalog");
    }

    public async Task DisposeAsync()
    {
        Kafka.Dispose();
        await Rabbit.DisposeAsync();
        await Catalog.DisposeAsync();
        await Infra.DisposeAsync();
    }
}
