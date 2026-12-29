# Search: поиск

Строит копию данных для чтения (read model) из событий Kafka и отвечает на поисковые запросы. Своих данных не создаёт: индекс можно удалить и построить заново.

| | |
|---|---|
| Порт | 5007 (снаружи `/api/search`) |
| Хранилище | OpenSearch, индексы `products` и `orders` |
| Читает Kafka | `product-events`, `order-events`, группа `search-indexer` |

## Устройство

```mermaid
flowchart LR
    kafka{{"Kafka<br/>2 темы по 3 партиции"}} --> idx["SearchIndexer"]
    idx -->|"PUT документ, version_type=external"| os[(OpenSearch)]
    api["SearchEndpoints"] --> q["SearchQueries<br/>чистые функции"]
    q --> api
    api --> os
```

## API

| Метод | Кто | Параметры |
|---|---|---|
| `GET /search/products` | все | `q`, `minPrice`, `maxPrice`, `inStock`, `sort` (`relevance`, `price_asc`, `price_desc`), `skip`, `take` (до 50) |
| `GET /search/orders` | свои заказы, нужен JWT | `status`, `skip`, `take` |

`userId` для поиска заказов берётся **из токена**, а не из параметров: иначе можно было бы читать чужие.

## Как ищутся товары

* Поля и веса: `sku^4`, `name^3`, `name.prefix^2`, `description`.
* `fuzziness: AUTO` прощает опечатки, `operator: and` требует все слова.
* `name.prefix` разложено на `edge_ngram` от 2 до 15 символов: поиск по началу слова.
* Цена и наличие идут в `filter`: они не влияют на релевантность и кэшируются.
* Вторичная сортировка по `productId`, чтобы страницы не «прыгали».

## Порядок и повторы

Kafka доставляет «как минимум один раз». Документ пишется с **внешней версией** из события: OpenSearch сам отвергает версию не новее имеющейся (`409`), и повтор или опоздавшее сообщение не откатит данные назад.

```mermaid
sequenceDiagram
    participant K as Kafka
    participant S as Search
    participant O as OpenSearch

    K->>S: ProductChanged v5
    S->>O: PUT, version=5
    O-->>S: 200
    K->>S: ProductChanged v4 (опоздало)
    S->>O: PUT, version=4
    O-->>S: 409, пропускаем
    S->>K: offset сохранён
```

## Перестроение индекса

1. Остановить Search.
2. Удалить индексы в OpenSearch (иначе внешняя версия отвергнет те же документы).
3. Запустить с новым именем группы: `Search__ConsumerGroup=search-indexer-v2`.

Новая группа читает темы с начала. Ограничение: у тем стандартный срок хранения Kafka (7 дней) без compaction, поэтому более старые события уже удалены. Для настоящего «перестроить с нуля» нужна тема с `cleanup.policy=compact` или повторная публикация из базы.

## Если OpenSearch недоступен

Потребитель не сдвигает offset и повторяет то же сообщение с паузами от 0,2 до 5 с, пока запись не получится ([Kafka.cs](../../src/Shop.BuildingBlocks/Messaging/Kafka.cs)). События не теряются, индекс догоняет после восстановления.

Пропускаются только сообщения, которые не получится записать никогда: неразбираемый JSON, пустое тело и ответ `400` от OpenSearch (документ не подходит под схему). Они остаются только в логе: dead-letter темы в проекте нет.

## Код и тесты

[Indexer](../../src/Shop.Search/Features/Indexer.cs), [OpenSearchClient](../../src/Shop.Search/Features/OpenSearchClient.cs), [SearchQueries](../../src/Shop.Search/Features/SearchQueries.cs). Тесты: [SearchQueriesTests](../../tests/Shop.UnitTests/Search/SearchQueriesTests.cs), [SearchTests](../../tests/Shop.IntegrationTests/Search/SearchTests.cs), [SearchOutageTests](../../tests/Shop.IntegrationTests/Search/SearchOutageTests.cs), [SearchIndexerFailureTests](../../tests/Shop.UnitTests/Search/SearchIndexerFailureTests.cs).
