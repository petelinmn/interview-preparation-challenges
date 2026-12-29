using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;
using Shop.BuildingBlocks.Messaging;

namespace Shop.Search.Features;

public sealed class OpenSearchOptions
{
    public string Url { get; set; } = "http://127.0.0.1:59200";
}

public sealed record SearchHits(long Total, IReadOnlyList<JsonElement> Items);

/// <summary>Тонкий клиент к REST API OpenSearch. Зависимость от пакета не нужна: нам хватает трёх вызовов.</summary>
public sealed class OpenSearchClient(HttpClient http, IOptions<InfraOptions> infra)
{
    public string ProductsIndex => infra.Value.Name("products");
    public string OrdersIndex => infra.Value.Name("orders");

    private readonly SemaphoreSlim _lock = new(1, 1);
    private bool _ready;

    /// <summary>Создаёт индексы с явной схемой (если их нет). Анализатор «prefix» даёт автодополнение по началу слова.</summary>
    public async Task EnsureIndicesAsync(CancellationToken ct)
    {
        if (_ready) return;
        await _lock.WaitAsync(ct);
        try
        {
            if (_ready) return;
            await CreateAsync(ProductsIndex, new JsonObject
            {
                ["settings"] = new JsonObject
                {
                    ["number_of_shards"] = 1, ["number_of_replicas"] = 0,
                    ["analysis"] = new JsonObject
                    {
                        ["analyzer"] = new JsonObject
                        {
                            ["prefix_analyzer"] = new JsonObject { ["tokenizer"] = "standard", ["filter"] = new JsonArray("lowercase", "edge") },
                        },
                        ["filter"] = new JsonObject
                        {
                            ["edge"] = new JsonObject { ["type"] = "edge_ngram", ["min_gram"] = 2, ["max_gram"] = 15 },
                        },
                    },
                },
                ["mappings"] = new JsonObject
                {
                    ["properties"] = new JsonObject
                    {
                        ["productId"] = new JsonObject { ["type"] = "keyword" },
                        ["sku"] = new JsonObject { ["type"] = "keyword" },
                        ["name"] = new JsonObject
                        {
                            ["type"] = "text",
                            ["fields"] = new JsonObject
                            {
                                ["raw"] = new JsonObject { ["type"] = "keyword" },
                                ["prefix"] = new JsonObject { ["type"] = "text", ["analyzer"] = "prefix_analyzer", ["search_analyzer"] = "standard" },
                            },
                        },
                        ["description"] = new JsonObject { ["type"] = "text" },
                        ["priceCents"] = new JsonObject { ["type"] = "long" },
                        ["available"] = new JsonObject { ["type"] = "integer" },
                    },
                },
            }, ct);
            await CreateAsync(OrdersIndex, new JsonObject
            {
                ["settings"] = new JsonObject { ["number_of_shards"] = 1, ["number_of_replicas"] = 0 },
                ["mappings"] = new JsonObject
                {
                    ["properties"] = new JsonObject
                    {
                        ["orderId"] = new JsonObject { ["type"] = "keyword" },
                        ["userId"] = new JsonObject { ["type"] = "keyword" },
                        ["status"] = new JsonObject { ["type"] = "keyword" },
                        ["totalCents"] = new JsonObject { ["type"] = "long" },
                        ["updatedAt"] = new JsonObject { ["type"] = "date" },
                    },
                },
            }, ct);
            _ready = true;
        }
        finally
        {
            _lock.Release();
        }
    }

    private async Task CreateAsync(string index, JsonObject body, CancellationToken ct)
    {
        using var response = await http.PutAsJsonAsync("/" + index, body, ct);
        if (response.IsSuccessStatusCode) return;
        var text = await response.Content.ReadAsStringAsync(ct);
        if (text.Contains("resource_already_exists_exception")) return;
        throw new HttpRequestException($"OpenSearch: не создан индекс {index}: {(int)response.StatusCode} {text}");
    }

    /// <summary>
    /// Индексирует документ с внешней версией: OpenSearch сам отвергает устаревшие версии (409).
    /// Поэтому повторы и перестановка сообщений в Kafka не откатят документ назад. true - записали, false - пропустили как устаревший.
    /// </summary>
    public async Task<bool> IndexAsync(string index, string id, long version, object document, CancellationToken ct)
    {
        await EnsureIndicesAsync(ct);
        using var response = await http.PutAsJsonAsync(
            $"/{index}/_doc/{Uri.EscapeDataString(id)}?version={version}&version_type=external", document, ct);
        if (response.StatusCode == HttpStatusCode.Conflict) return false;
        // 400 - документ не подходит под схему индекса: повтор не поможет, а очередь за ним встанет.
        if (response.StatusCode == HttpStatusCode.BadRequest)
            throw new PoisonMessageException($"OpenSearch отверг документ {index}/{id}: {await response.Content.ReadAsStringAsync(ct)}");
        response.EnsureSuccessStatusCode();
        return true;
    }

    public async Task RefreshAsync(CancellationToken ct = default)
    {
        await EnsureIndicesAsync(ct);
        (await http.PostAsync($"/{ProductsIndex},{OrdersIndex}/_refresh", null, ct)).EnsureSuccessStatusCode();
    }

    public async Task<SearchHits> SearchAsync(string index, JsonObject query, CancellationToken ct)
    {
        await EnsureIndicesAsync(ct);
        using var response = await http.PostAsJsonAsync($"/{index}/_search", query, ct);
        response.EnsureSuccessStatusCode();
        using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
        var hits = doc.RootElement.GetProperty("hits");
        var total = hits.GetProperty("total").GetProperty("value").GetInt64();
        var items = hits.GetProperty("hits").EnumerateArray().Select(h => h.GetProperty("_source").Clone()).ToList();
        return new SearchHits(total, items);
    }

    public async Task<bool> PingAsync(CancellationToken ct)
    {
        try { return (await http.GetAsync("/_cluster/health", ct)).IsSuccessStatusCode; }
        catch (HttpRequestException) { return false; }
    }
}

public sealed class OpenSearchHealthCheck(OpenSearchClient os) : Microsoft.Extensions.Diagnostics.HealthChecks.IHealthCheck
{
    public async Task<Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult> CheckHealthAsync(
        Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckContext context, CancellationToken ct = default) =>
        await os.PingAsync(ct)
            ? Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy()
            : Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Unhealthy("OpenSearch недоступен");
}
