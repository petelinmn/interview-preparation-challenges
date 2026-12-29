using System.Net;
using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;
using Shop.Search.Features;

namespace Shop.UnitTests.Search;

/// <summary>Какие ошибки индексатора потребитель Kafka повторяет, а какие пропускает.</summary>
public class SearchIndexerFailureTests
{
    private sealed class Stub(HttpStatusCode documentStatus) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(new HttpResponseMessage(
                request.RequestUri!.AbsolutePath.Contains("/_doc/") ? documentStatus : HttpStatusCode.OK));
    }

    private static Task IndexAsync(HttpStatusCode status, string? payload = null)
    {
        var http = new HttpClient(new Stub(status)) { BaseAddress = new Uri("http://opensearch.test") };
        var indexer = new SearchIndexer(new OpenSearchClient(http, Options.Create(new InfraOptions())),
            NullLogger<SearchIndexer>.Instance);
        payload ??= Json.Serialize(new ProductChanged(Guid.NewGuid(), "SKU", "имя", "", 100, 1, 1));
        return indexer.HandleAsync(Topics.ProductEvents, "key", nameof(ProductChanged), payload, CancellationToken.None);
    }

    [Theory]
    [InlineData(HttpStatusCode.ServiceUnavailable)]
    [InlineData(HttpStatusCode.TooManyRequests)]
    [InlineData(HttpStatusCode.InternalServerError)]
    public async Task TemporaryFailure_IsRetryable(HttpStatusCode status) =>
        await Assert.ThrowsAsync<HttpRequestException>(() => IndexAsync(status));

    [Fact]
    public async Task RejectedDocument_IsPoison() =>
        await Assert.ThrowsAsync<PoisonMessageException>(() => IndexAsync(HttpStatusCode.BadRequest));

    [Fact]
    public async Task BrokenJson_IsPoison() =>
        await Assert.ThrowsAsync<JsonException>(() => IndexAsync(HttpStatusCode.OK, "это не JSON"));

    [Fact]
    public async Task EmptyMessage_IsPoison() =>
        await Assert.ThrowsAsync<PoisonMessageException>(() => IndexAsync(HttpStatusCode.OK, "null"));
}
