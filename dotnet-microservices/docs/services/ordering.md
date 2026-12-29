# Ordering: заказы и сага

Центр проекта. Принимает заказ, хранит его статус и **руководит сагой**: отправляет команды Catalog и Payment, ждёт ответы и решает, что делать дальше.

| | |
|---|---|
| Порт | 5004 (снаружи через Gateway: `/api/orders`) |
| Хранилище | PostgreSQL, база `ordering` |
| Синхронно вызывает | Basket и Catalog по gRPC |
| Асинхронно | RabbitMQ (команды и ответы), Kafka `order-events` |

## Устройство

```mermaid
flowchart LR
    api["OrderEndpoints<br/>REST"] --> order
    api -->|gRPC| ext["Basket, Catalog"]
    consume["Обработчики ответов<br/>StockReserved, PaymentFailed, ..."] --> saga["OrderSaga<br/>inbox + FOR UPDATE"]
    sweeper["StuckOrderSweeper<br/>раз в 10 с"] --> saga
    api -->|отмена| saga
    saga --> order["Order<br/>конечный автомат"]
    saga --> db[("orders, order_items,<br/>outbox_messages, inbox_messages")]
    api --> db
    db --> pub["OutboxPublisher"]
    pub --> rmq{{RabbitMQ}}
    pub --> kafka{{Kafka}}
```

Главная идея: [`Order`](../../src/Shop.Ordering/Domain/Order.cs) не знает ни о базе, ни о брокерах. Каждый переход возвращает список сообщений, а [`OrderSaga`](../../src/Shop.Ordering/Features/OrderSaga.cs) кладёт их в outbox в той же транзакции. Поэтому автомат проверяется обычными модульными тестами.

## REST API

Все методы требуют JWT.

| Метод | Что делает | Ответы |
|---|---|---|
| `POST /orders` | оформить заказ из корзины; тела нет, заголовок `Idempotency-Key` по желанию | `202`, `400` (пустая корзина, длинный ключ), `409` (нет товара), `503` (Basket или Catalog недоступен) |
| `GET /orders?skip=&take=` | свои заказы, новые сверху, `take` до 100 | `200` |
| `GET /orders/{id}` | один заказ; чужой виден только админу | `200`, `404` |
| `POST /orders/{id}/cancel` | отменить свой незавершённый заказ | `200`, `404`, `409` |

Чужой заказ отвечает `404`, а не `403`: так не раскрывается сам факт его существования.

## Оформление заказа внутри сервиса

```mermaid
sequenceDiagram
    autonumber
    participant U as Клиент
    participant O as Ordering
    participant B as Basket
    participant C as Catalog
    participant DB as ordering DB

    U->>O: POST /orders + Idempotency-Key
    O->>DB: есть заказ с этим ключом?
    alt уже есть
        O-->>U: 202, тот же заказ
    else новый
        O->>B: GetBasket
        O->>C: GetProducts
        O->>O: проверка наличия, фиксация цен
        O->>DB: заказ + ReserveStock + OrderStatusChanged (одна транзакция)
        O->>B: ClearBasket (после коммита)
        O-->>U: 202 Accepted
    end
```

* Цены и названия **копируются в заказ**: изменение товара позже не меняет старые заказы.
* Два параллельных запроса с одним ключом: уникальный индекс `(UserId, IdempotencyKey)` пропускает один, второй ловит нарушение и возвращает заказ победителя.
* Если `ClearBasket` не удался, заказ всё равно создан: очистка корзины не стоит отказа в заказе.

## Конечный автомат

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> StockReserved: StockReserved / ChargePayment
    Pending --> Failed: StockRejected или таймаут 60 с
    Pending --> Cancelled: отмена клиентом
    StockReserved --> Confirmed: PaymentSucceeded / OrderConfirmed
    StockReserved --> Failed: PaymentFailed или таймаут 120 с
    StockReserved --> Cancelled: отмена клиентом
    Confirmed --> [*]
    Failed --> [*]
    Cancelled --> [*]
```

Опоздавшие ответы тоже предусмотрены, и это самая частая тема вопросов про саги:

| Пришло | Заказ уже | Действие |
|---|---|---|
| `StockReserved` | `Failed` / `Cancelled` | отправить `ReleaseStock`: резерв опоздал |
| `PaymentSucceeded` | `Failed` / `Cancelled` | отправить `RefundPayment`: деньги надо вернуть |
| любой повтор | уже в нужном статусе | ничего |

## Сообщения

| Получает (очередь `ordering`) | Отправляет |
|---|---|
| `StockReserved`, `StockRejected`, `PaymentSucceeded`, `PaymentFailed` | RabbitMQ: `ReserveStock`, `ReleaseStock`, `ChargePayment`, `RefundPayment`, `OrderConfirmed`, `OrderFailed` |
| | Kafka `order-events` (ключ `orderId`): `OrderStatusChanged` при каждой смене статуса |

## Защита от гонок

1. **Inbox**: пара `(MessageId, consumer)` вставляется в транзакции обработки; повтор сообщения пропускается.
2. **`SELECT ... FOR UPDATE`** на строке заказа: ответ саги, отмена клиентом и таймаут не выполняются одновременно.
3. **`FOR UPDATE SKIP LOCKED`** в [sweeper](../../src/Shop.Ordering/Features/StuckOrderSweeper.cs) и outbox: несколько реплик не берут одни и те же строки.
4. **`Version`** растёт при каждом переходе и служит внешней версией документа в поиске.

## Настройки

`Sweeper:IntervalSeconds` = 10, `Sweeper:PendingTimeoutSeconds` = 60, `Sweeper:StockReservedTimeoutSeconds` = 120. За один проход закрывается до 50 заказов. Время берётся из `TimeProvider`, поэтому тесты двигают часы вручную.

## Тесты

[OrderTests](../../tests/Shop.UnitTests/Ordering/OrderTests.cs) (автомат), [OrderingTests](../../tests/Shop.IntegrationTests/Ordering/OrderingTests.cs) (API, идемпотентность, dead-letter), [SagaTests](../../tests/Shop.IntegrationTests/Saga/SagaTests.cs) (сага целиком).

## Вопросы для самопроверки

<details>
<summary>Это оркестрация или хореография?</summary>

Оркестрация: Ordering отправляет участникам команды и по их ответам решает следующий шаг. Catalog и Payment не знают друг о друге. Транспорт при этом асинхронный, что не делает сагу хореографией.
</details>

<details>
<summary>Почему заказ отвечает 202, а не 201?</summary>

Заказ принят, но ещё не выполнен: резерв и оплата идут асинхронно. Клиент опрашивает `GET /orders/{id}` до финального статуса.
</details>

<details>
<summary>Что будет, если Payment лежит пять минут?</summary>

`ChargePayment` ждёт в очереди `payment`. Через 120 с sweeper переведёт заказ в `Failed` и снимет резерв. Когда Payment поднимется и спишет деньги, придёт `PaymentSucceeded` на закрытый заказ, и Ordering отправит `RefundPayment`.
</details>
