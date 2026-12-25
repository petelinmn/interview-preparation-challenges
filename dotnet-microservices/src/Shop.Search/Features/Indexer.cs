using System.Text.Json;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;

namespace Shop.Search.Features;

/// <summary>
/// Читает факты из Kafka и обновляет поисковый индекс. Индекс - производные данные: его можно удалить
/// и построить заново, сбросив offset группы (Kafka хранит историю). Обработка идемпотентна благодаря внешней версии.
/// </summary>
public sealed class SearchIndexer(OpenSearchClient search, ILogger<SearchIndexer> log) : IKafkaHandler
{
    public async Task HandleAsync(string topic, string key, string type, string payload, CancellationToken ct)
    {
        switch (type)
        {
            case nameof(ProductChanged):
                var p = JsonSerializer.Deserialize<ProductChanged>(payload, Json.Options)
                        ?? throw new InvalidOperationException("Пустое сообщение ProductChanged");
                var written = await search.IndexAsync(search.ProductsIndex, p.ProductId.ToString(), p.Version, new
                {
                    productId = p.ProductId, sku = p.Sku, name = p.Name, description = p.Description,
                    priceCents = p.PriceCents, available = p.Available, version = p.Version,
                }, ct);
                if (!written)
                    log.LogDebug("Товар {Id} v{Version}: устаревшая версия, пропускаем", p.ProductId, p.Version);
                break;

            case nameof(OrderStatusChanged):
                var o = JsonSerializer.Deserialize<OrderStatusChanged>(payload, Json.Options)
                        ?? throw new InvalidOperationException("Пустое сообщение OrderStatusChanged");
                await search.IndexAsync(search.OrdersIndex, o.OrderId.ToString(), o.Version, new
                {
                    orderId = o.OrderId, userId = o.UserId, status = o.Status, totalCents = o.TotalCents,
                    items = o.Items, version = o.Version, updatedAt = DateTimeOffset.UtcNow,
                }, ct);
                break;

            default:
                log.LogWarning("Неизвестный тип сообщения {Type} в теме {Topic}", type, topic);
                break;
        }
    }
}
