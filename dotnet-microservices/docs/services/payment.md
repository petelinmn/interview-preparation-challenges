# Payment: списание денег

Получает команду, вызывает внешний платёжный шлюз и отвечает результатом. Бизнес-API по HTTP нет, только проверки здоровья.

| | |
|---|---|
| Порт | 5005 (только `/health`) |
| Хранилище | PostgreSQL `payment`: `payments` (ключ `OrderId`), outbox, inbox |
| Очередь RabbitMQ | `payment`: `ChargePayment`, `RefundPayment` |
| Отправляет | `PaymentSucceeded`, `PaymentFailed` |
| Внешняя система | [мок шлюза](#мок-платёжного-шлюза), порт 5008 |

## Списание

```mermaid
sequenceDiagram
    autonumber
    participant R as RabbitMQ
    participant P as Payment
    participant DB as payment DB
    participant G as Шлюз

    R->>P: ChargePayment(orderId, сумма)
    P->>DB: есть платёж по orderId?
    opt платежа нет
        P->>G: POST /charge, Idempotency-Key = orderId
        G-->>P: 200, 402 или ошибка
    end
    P->>DB: inbox + запись платежа + ответ в outbox (одна транзакция)
```

Шлюз вызывается **вне транзакции**: соединение с базой и блокировки не держатся на время сетевого вызова. Если процесс упадёт между списанием и записью, сообщение доставится повторно, шлюз по тому же ключу вернёт прежний результат.

Три защиты от двойного списания: ключ идемпотентности у шлюза, первичный ключ `OrderId` в `payments`, inbox по `MessageId`.

## Статусы платежа

```mermaid
stateDiagram-v2
    [*] --> Succeeded: шлюз одобрил
    [*] --> Declined: шлюз отклонил (402)
    [*] --> GatewayUnavailable: шлюз не ответил
    Succeeded --> Refunded: RefundPayment
```

## Защита вызова шлюза

Настроена в [GatewayRegistration](../../src/Shop.Payment/Features/GatewayRegistration.cs) через `AddStandardResilienceHandler`; значения меняются в секции `Gateway`.

| Параметр | Значение |
|---|---|
| таймаут одной попытки | 1,5 с |
| повторы | 2 (всего 3 попытки), пауза от 200 мс с нарастанием |
| общий таймаут | 8 с |
| размыкатель | окно 10 с, от 10 вызовов, доля ошибок 50 %, пауза 5 с |

```mermaid
stateDiagram-v2
    direction LR
    Closed --> Open: половина вызовов в окне неудачна
    Open --> HalfOpen: прошло 5 с
    HalfOpen --> Closed: пробный вызов успешен
    HalfOpen --> Open: пробный вызов неудачен
```

Ответ `402` (отказ банка) не повторяется: это результат, а не сбой.

Обработка идёт внутри потребителя очереди с `prefetch = 16`, то есть на реплику приходится не больше 16 одновременных списаний. Это ограничивает пропускную способность саги при медленном шлюзе.

## Известные ограничения

* **«Списали, но ответ потерялся».** Если все попытки закончились таймаутом, платёж записывается как `GatewayUnavailable` и заказ падает. Настоящий шлюз мог при этом списать деньги, а сверки (reconciliation) в проекте нет. В боевой системе статус неизвестного платежа выясняют запросом к шлюзу или по webhook.
* **Возврат только отмечается** в базе: шлюз при `RefundPayment` не вызывается.

## Мок платёжного шлюза

Отдельный сервис [Shop.PaymentGateway.Mock](../../src/Shop.PaymentGateway.Mock/Program.cs), изображающий чужую систему.

| Ручка | Назначение |
|---|---|
| `POST /charge` | списание; повтор с тем же `Idempotency-Key` возвращает прежний результат |
| `GET/PUT/DELETE /chaos` | прочитать, изменить на лету, обнулить «неприятности» |
| `GET /stats` | сколько списаний и сколько одобрено |

По умолчанию: задержка 80 ± 40 мс, 2 % ответов `503`, 1 % зависаний на 30 с. Сумма, оканчивающаяся на 666 копеек (например, 16,66), всегда отклоняется. Память мока не переживает перезапуск.

## Код и тесты

[PaymentHandlers](../../src/Shop.Payment/Features/PaymentHandlers.cs), [PaymentGateway](../../src/Shop.Payment/Features/PaymentGateway.cs). Тесты: [PaymentGatewayClientTests](../../tests/Shop.UnitTests/Payment/PaymentGatewayClientTests.cs), [ChaosPolicyTests](../../tests/Shop.UnitTests/Payment/ChaosPolicyTests.cs), [SagaTests](../../tests/Shop.IntegrationTests/Saga/SagaTests.cs).
