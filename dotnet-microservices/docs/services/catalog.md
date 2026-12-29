# Catalog: товары и остатки

Владелец товаров, цен и остатков. Отвечает клиентам по REST, соседним сервисам по gRPC, участвует в саге и публикует изменения товаров для поиска.

| | |
|---|---|
| Порты | 5002 (REST, снаружи `/api/products`), 5012 (gRPC, только внутри) |
| Хранилище | PostgreSQL `catalog`, кэш в Redis |
| Асинхронно | очередь RabbitMQ `catalog`, Kafka `product-events` |

## Устройство

```mermaid
flowchart LR
    rest["ProductEndpoints<br/>REST"] --> cache["ProductCache<br/>Redis, TTL 30 с"]
    rest --> db[("products, stock_reservations,<br/>outbox_messages, inbox_messages")]
    grpc["CatalogGrpcService<br/>GetProducts"] --> db
    rmq{{RabbitMQ}} --> h["StockHandlers<br/>резерв, снятие, списание"]
    h --> db
    h -->|инвалидация| cache
    db --> pub[OutboxPublisher]
    pub --> rmq
    pub --> kafka{{"Kafka product-events"}}
```

## REST API

| Метод | Кто | Что делает |
|---|---|---|
| `GET /products?skip=&take=` | все | список по названию, `take` до 100 |
| `GET /products/{id}` | все | карточка, **cache-aside** через Redis |
| `POST /products` | admin | создать; `409`, если артикул занят |
| `PUT /products/{id}` | admin | изменить; остаток не может стать меньше резерва |

gRPC: `GetProducts(ids)`, до 200 идентификаторов за вызов, контракт в [catalog.proto](../../src/Shop.BuildingBlocks/Protos/catalog.proto). Читает **из базы, минуя кэш**: цена заказа должна быть актуальной.

## Резерв остатков

У товара два числа: `Stock` (на складе) и `Reserved` (занято неоплаченными заказами). Продать можно `Available = Stock - Reserved`.

```mermaid
stateDiagram-v2
    direction LR
    [*] --> Свободно
    Свободно --> Зарезервировано: ReserveStock, Reserved растёт
    Зарезервировано --> Свободно: ReleaseStock, Reserved уменьшается
    Зарезервировано --> Продано: OrderConfirmed, уменьшаются Reserved и Stock
    Продано --> [*]
```

```mermaid
sequenceDiagram
    autonumber
    participant R as RabbitMQ
    participant C as Catalog
    participant DB as catalog DB
    participant Cache as Redis

    R->>C: ReserveStock(orderId, позиции)
    C->>DB: BEGIN, запись в inbox
    C->>DB: SELECT ... ORDER BY Id FOR UPDATE
    alt всего хватает
        C->>DB: Reserved, stock_reservations, outbox StockReserved и ProductChanged
    else чего-то не хватает
        C->>DB: outbox StockRejected, остатки не меняются
    end
    C->>DB: COMMIT
    C->>Cache: удалить карточки изменённых товаров
```

* **Всё или ничего**: сначала проверяются все позиции, потом меняется хоть одна.
* **Порядок блокировок по `Id`** исключает взаимную блокировку двух заказов с одними товарами.
* **Ограничение в базе** `ck_stock_nonneg` не даст уйти в минус, даже если в коде ошибка.
* `ReleaseStock` без резерва ничего не делает, поэтому компенсацию можно слать всегда.

## Кэш

Ключ `catalog:product:{id}`, TTL 30 с, удаляется при любом изменении. Если Redis недоступен, [RedisJsonCache](../../src/Shop.BuildingBlocks/Caching/RedisJsonCache.cs) считает это промахом и сервис работает на базе. Короткий TTL ограничивает устаревание при гонке «ключ удалили, а медленный читатель записал старое значение».

## Известное ограничение

`PUT /products/{id}` читает товар **без блокировки** и без токена конкурентности, а сага меняет те же строки. Если правка администратора пересечётся с резервом или списанием, возможны две неприятности: потерянное изменение `Stock` и два события `ProductChanged` с одинаковым `Version` (поиск отбросит второе и останется со старыми данными). Лечится `FOR UPDATE` в обработчике или `IsConcurrencyToken()` на `Version` с повтором. Хорошая тема для самостоятельной доработки.

## Код и тесты

[Product](../../src/Shop.Catalog/Domain/Product.cs), [StockHandlers](../../src/Shop.Catalog/Features/StockHandlers.cs), [ProductEndpoints](../../src/Shop.Catalog/Features/ProductEndpoints.cs). Тесты: [ProductTests](../../tests/Shop.UnitTests/Catalog/ProductTests.cs), [CatalogTests](../../tests/Shop.IntegrationTests/Catalog/CatalogTests.cs).
