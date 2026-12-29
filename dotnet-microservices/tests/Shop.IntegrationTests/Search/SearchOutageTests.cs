using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;
using Shop.Search;
using Shop.Search.Features;

namespace Shop.IntegrationTests.Search;

/// <summary>Отдельный срез инфраструктуры: в общем индексе событие проиндексировал бы соседний здоровый экземпляр.</summary>
public class SearchOutageTests
{
    private sealed class Outage : DelegatingHandler
    {
        private int _rejected;
        public volatile bool Down = true;
        public int Rejected => _rejected;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (!Down || !request.RequestUri!.AbsolutePath.Contains("/_doc/"))
                return base.SendAsync(request, ct);
            Interlocked.Increment(ref _rejected);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        }
    }

    [Fact]
    public async Task EventsReceivedDuringOpenSearchOutage_AreIndexedAfterRecovery()
    {
        var infra = new ShopInfra();
        await infra.InitializeAsync();
        try
        {
            var outage = new Outage();
            await using var search = new ServiceFactory<SearchApi>(infra, "search", configureServices:
                s => s.AddHttpClient<OpenSearchClient>().AddHttpMessageHandler(() => outage));
            var http = search.CreateClient();
            var word = "авария" + Guid.NewGuid().ToString("N")[..6];
            var product = new ProductChanged(Guid.NewGuid(), "SKU-1", word, "", 100, 1, 1);

            await search.Service<IKafkaPublisher>().PublishAsync(Topics.ProductEvents, product.ProductId.ToString(),
                product.MessageId, nameof(ProductChanged), Json.Serialize(product), null);

            // Больше трёх неудач: прежний потребитель к этому моменту уже пропустил бы событие.
            await Eventually.ConditionAsync(() => Task.FromResult(outage.Rejected >= 5), "пять отказов OpenSearch", 40);
            outage.Down = false;

            await Eventually.ConditionAsync(async () =>
                (await http.GetFromJsonAsync<SearchEndpoints.ProductPage>("/search/products?q=" + word,
                    new JsonSerializerOptions(JsonSerializerDefaults.Web)))!.Total == 1, "товар после восстановления", 40);
        }
        finally
        {
            await infra.DisposeAsync();
        }
    }
}
