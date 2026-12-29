# Basket: корзина

Самый простой сервис с состоянием: корзина живёт только в Redis. Цены не хранит, а каждый раз спрашивает у Catalog.

| | |
|---|---|
| Порты | 5003 (REST, снаружи `/api/basket`), 5013 (gRPC, только внутри) |
| Хранилище | Redis, хеш `basket:{userId}` (поле `productId`, значение `quantity`), TTL 7 дней |
| Синхронно вызывает | Catalog по gRPC |
| Брокеры | не использует |

## API

| Метод | Что делает | Ответы |
|---|---|---|
| `GET /basket` | корзина с названиями, ценами и суммой | `200` |
| `PUT /basket/items/{productId}` `{ "quantity": 2 }` | задать количество, `0` удаляет | `204`, `400`, `404`, `409`, `503` |
| `DELETE /basket/items/{productId}` | убрать позицию | `204` |
| `DELETE /basket` | очистить | `204` |

Ограничения: до 99 штук в позиции, до 50 позиций. gRPC для Ordering: `GetBasket`, `ClearBasket` ([basket.proto](../../src/Shop.BuildingBlocks/Protos/basket.proto)).

`PUT` задаёт количество, а не прибавляет: повтор запроса безопасен (идемпотентность по смыслу HTTP).

## Деградация вместо ошибки

```mermaid
sequenceDiagram
    participant U as Клиент
    participant B as Basket
    participant R as Redis
    participant C as Catalog

    U->>B: GET /basket
    B->>R: HGETALL basket:userId
    B->>C: GetProducts (дедлайн 3 с, до 3 попыток)
    alt каталог отвечает
        B-->>U: позиции с ценами и суммой
    else каталог недоступен
        B-->>U: только id и количества, degraded = true
    end
```

Чтение деградирует, а запись нет: `PUT` при недоступном каталоге отвечает `503`, потому что без каталога нельзя проверить, что товар существует и есть в наличии.

Проверка наличия в корзине **предварительная**: товар не резервируется, окончательно решает сага.

## Код и тесты

[BasketEndpoints](../../src/Shop.Basket/Features/BasketEndpoints.cs), [BasketStore](../../src/Shop.Basket/Data/BasketStore.cs), [BasketRules](../../src/Shop.Basket/Domain/BasketRules.cs), общий [gRPC-клиент с дедлайном и повторами](../../src/Shop.BuildingBlocks/Clients/Clients.cs). Тесты: [BasketRulesTests](../../tests/Shop.UnitTests/Basket/BasketRulesTests.cs), [BasketTests](../../tests/Shop.IntegrationTests/Basket/BasketTests.cs).
