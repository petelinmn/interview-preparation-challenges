using System.Text.Json.Nodes;

namespace Shop.Search.Features;

public sealed record ProductSearch(string? Q, long? MinPriceCents, long? MaxPriceCents, bool InStockOnly, int Skip, int Take, string Sort = "relevance");

/// <summary>Строит тела запросов к OpenSearch. Чистые функции: легко проверять без кластера.</summary>
public static class SearchQueries
{
    public const int MaxTake = 50;

    public static JsonObject Products(ProductSearch s)
    {
        var must = new JsonArray();
        var filter = new JsonArray();

        if (!string.IsNullOrWhiteSpace(s.Q))
        {
            // name весит втрое больше description; fuzziness прощает опечатки; prefix-поле даёт «поиск на лету».
            must.Add(new JsonObject
            {
                ["multi_match"] = new JsonObject
                {
                    ["query"] = s.Q.Trim(),
                    ["fields"] = new JsonArray("name^3", "name.prefix^2", "description", "sku^4"),
                    ["fuzziness"] = "AUTO",
                    ["operator"] = "and",
                },
            });
        }

        if (s.MinPriceCents is not null || s.MaxPriceCents is not null)
        {
            var range = new JsonObject();
            if (s.MinPriceCents is { } min) range["gte"] = min;
            if (s.MaxPriceCents is { } max) range["lte"] = max;
            filter.Add(new JsonObject { ["range"] = new JsonObject { ["priceCents"] = range } });
        }

        if (s.InStockOnly)
            filter.Add(new JsonObject { ["range"] = new JsonObject { ["available"] = new JsonObject { ["gt"] = 0 } } });

        var query = new JsonObject
        {
            ["bool"] = new JsonObject { ["must"] = must.Count == 0 ? new JsonArray(new JsonObject { ["match_all"] = new JsonObject() }) : must, ["filter"] = filter },
        };

        return new JsonObject
        {
            ["from"] = Math.Max(s.Skip, 0),
            ["size"] = Math.Clamp(s.Take, 1, MaxTake),
            ["track_total_hits"] = true,
            ["query"] = query,
            ["sort"] = Sort(s.Sort, hasText: !string.IsNullOrWhiteSpace(s.Q)),
        };
    }

    private static JsonArray Sort(string sort, bool hasText) => sort switch
    {
        "price_asc" => new JsonArray(new JsonObject { ["priceCents"] = "asc" }, new JsonObject { ["productId"] = "asc" }),
        "price_desc" => new JsonArray(new JsonObject { ["priceCents"] = "desc" }, new JsonObject { ["productId"] = "asc" }),
        // по релевантности; при равенстве (и без текста) - стабильный порядок, чтобы пагинация не «прыгала»
        _ => new JsonArray(hasText ? new JsonObject { ["_score"] = "desc" } : new JsonObject { ["name.raw"] = "asc" },
            new JsonObject { ["productId"] = "asc" }),
    };

    /// <summary>Заказы только одного пользователя: фильтр по userId обязателен, иначе утечка чужих данных.</summary>
    public static JsonObject Orders(Guid userId, string? status, int skip, int take)
    {
        var filter = new JsonArray(new JsonObject { ["term"] = new JsonObject { ["userId"] = userId.ToString() } });
        if (!string.IsNullOrWhiteSpace(status))
            filter.Add(new JsonObject { ["term"] = new JsonObject { ["status"] = status } });

        return new JsonObject
        {
            ["from"] = Math.Max(skip, 0),
            ["size"] = Math.Clamp(take, 1, MaxTake),
            ["track_total_hits"] = true,
            ["query"] = new JsonObject { ["bool"] = new JsonObject { ["filter"] = filter } },
            ["sort"] = new JsonArray(new JsonObject { ["updatedAt"] = "desc" }, new JsonObject { ["orderId"] = "asc" }),
        };
    }
}
