using Microsoft.Extensions.DependencyInjection;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;
using Shop.Search;
using Shop.Search.Features;

namespace Shop.IntegrationTests.Search;

/// <summary>Search против настоящих Kafka и OpenSearch. События публикуются так же, как это делают Catalog и Ordering.</summary>
public sealed class SearchFixture : IAsyncLifetime
{
    public ShopInfra Infra { get; } = new();
    public ServiceFactory<SearchApi> Search { get; private set; } = null!;

    public OpenSearchClient OpenSearch => Search.Service<OpenSearchClient>();

    public async Task InitializeAsync()
    {
        await Infra.InitializeAsync();
        Search = Start("search-indexer");
        _ = Search.Server;
    }

    /// <summary>Ещё один экземпляр Search с другой группой потребителей: читает историю Kafka с начала (перестроение индекса).</summary>
    public ServiceFactory<SearchApi> Start(string group) =>
        new(Infra, "search", new Dictionary<string, string?> { ["Search:ConsumerGroup"] = group });

    public async Task PublishAsync(string topic, string key, Message message)
    {
        var kafka = Search.Service<IKafkaPublisher>();
        await kafka.PublishAsync(topic, key, message.MessageId, message.GetType().Name, Json.Serialize(message), null);
    }

    public Task PublishAsync(ProductChanged p) => PublishAsync(Topics.ProductEvents, p.ProductId.ToString(), p);

    public Task PublishAsync(OrderStatusChanged o) => PublishAsync(Topics.OrderEvents, o.OrderId.ToString(), o);

    public async Task DisposeAsync()
    {
        await Search.DisposeAsync();
        await Infra.DisposeAsync();
    }
}
