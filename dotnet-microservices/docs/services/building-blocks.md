# BuildingBlocks: общая библиотека

[Shop.BuildingBlocks](../../src/Shop.BuildingBlocks) подключается ко всем сервисам. В ней только техническая обвязка и контракты, бизнес-логики нет.

| Папка | Что внутри |
|---|---|
| `Contracts`, `Protos` | [сообщения](../../src/Shop.BuildingBlocks/Contracts/Messages.cs) и gRPC-контракты |
| `Messaging` | outbox, inbox, RabbitMQ, Kafka, распространение трассы |
| `Clients` | gRPC-клиенты с дедлайном 3 с и повторами при `Unavailable` |
| `Security` | выпуск и проверка JWT |
| `Caching` | JSON-кэш в Redis, проверка здоровья |
| `Hosting` | OpenTelemetry, EF Core (пул 30), `/health/live`, `/health/ready` |

## Outbox и inbox

```mermaid
sequenceDiagram
    participant H as Обработчик
    participant DB as База сервиса
    participant P as OutboxPublisher
    participant B as Брокер
    participant C as Потребитель

    H->>DB: данные + outbox_messages (одна транзакция)
    P->>DB: до 200 неотправленных, FOR UPDATE SKIP LOCKED
    P->>B: публикация пачки параллельно
    B-->>P: подтверждения
    P->>DB: SentAt у подтверждённых
    B->>C: доставка (возможно, повторная)
    C->>C: INSERT в inbox ON CONFLICT DO NOTHING
```

Если пачка пуста, публикатор ждёт `Infra:OutboxPollMs` (300 мс). Это нижняя граница задержки на каждом шаге саги.

## Топология RabbitMQ

```mermaid
flowchart LR
    pub[Публикаторы] --> ex{{"shop (topic)<br/>ключ = имя типа"}}
    ex --> q1[["catalog"]]
    ex --> q2[["ordering"]]
    ex --> q3[["payment"]]
    ex --> q4[["notification"]]
    q1 & q2 & q3 & q4 -.->|"после 5 доставок"| dlx{{"shop.dead-letter (direct)"}}
    dlx -->|catalog| d1[["catalog.dlq"]]
    dlx -->|ordering| d2[["ordering.dlq"]]
    dlx -->|payment| d3[["payment.dlq"]]
    dlx -->|notification| d4[["notification.dlq"]]
```

Очереди кворумные, сообщения persistent, публикация с подтверждениями (publisher confirms).

Обменник dead-letter общий, но direct: очередь задаёт `x-dead-letter-routing-key` со своим именем, и «отравленное» сообщение попадает только в свою `.dlq`. С fanout оно копировалось бы во все четыре.

Аргументы существующей очереди RabbitMQ изменить нельзя. Если стенд создан старой версией (обменник `shop.dlx`), сервисы пишут в лог `PRECONDITION_FAILED` и не подписываются. Нужно один раз удалить очереди (сообщения в них пропадут), сервисы объявят их заново:

```bash
for q in catalog ordering payment notification; do
  docker exec shopms-rabbitmq-1 rabbitmqctl delete_queue $q
  docker exec shopms-rabbitmq-1 rabbitmqctl delete_queue $q.dlq
done
```

## Kafka

Продюсер: `acks=all`, `enable.idempotence=true`. Потребитель: offset сохраняется после обработки, коммит в брокер раз в секунду.

```mermaid
flowchart LR
    m[Сообщение] --> h{Обработчик}
    h -->|успех| ok[сохранить offset]
    h -->|"PoisonMessageException,<br/>JsonException"| skip["ошибка в лог,<br/>сохранить offset"]
    h -->|любая другая ошибка| wait["Seek на то же смещение,<br/>пауза 0,2 ... 5 с"] --> m
```

Временная ошибка повторяется без ограничения: партиция ждёт, но данные не теряются. Обратная сторона: непредвиденная ошибка в коде обработчика тоже остановит партицию, это видно по росту consumer lag и предупреждениям в логе.

## Трассировка

`traceparent` сохраняется в outbox и передаётся в заголовках сообщений, потребитель продолжает трассу из заголовка.

Тонкое место: outbox публикует из фоновой задачи, где текущей активности нет. Поэтому публикаторы берут родителя из сохранённого `TraceParent` ([Telemetry.StartProducer](../../src/Shop.BuildingBlocks/Messaging/Telemetry.cs)). Без этого `StartActivity` начинал бы новую трассу, и цепочка обрывалась бы на каждом outbox.

## Компромисс общей библиотеки

Она ускоряет разработку, но связывает сервисы: изменение контракта требует пересборки всех. В больших системах контракты выносят в версионируемые пакеты и меняют только обратно совместимо.

## Тесты

[tests/Shop.UnitTests/BuildingBlocks](../../tests/Shop.UnitTests/BuildingBlocks): деньги, JWT, сериализация сообщений, модель outbox. [tests/Shop.IntegrationTests/Messaging](../../tests/Shop.IntegrationTests/Messaging): dead-letter, трасса, отравленное сообщение Kafka.
