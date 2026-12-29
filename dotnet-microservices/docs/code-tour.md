# Маршрут чтения кода

Читать проект по папкам тяжело. Проще пройти за одним заказом: на это уходит весь набор приёмов.

```mermaid
flowchart TB
    s1["1. Вход<br/>Gateway"] --> s2["2. Приём заказа<br/>OrderEndpoints"]
    s2 --> s3["3. Outbox<br/>Outbox, OutboxPublisher"]
    s3 --> s4["4. Резерв<br/>StockHandlers"]
    s4 --> s5["5. Переход саги<br/>OrderSaga, Order"]
    s5 --> s6["6. Оплата<br/>PaymentHandlers"]
    s6 --> s7["7. Итог<br/>Notification, Catalog"]
    s7 --> s8["8. Поиск<br/>SearchIndexer"]
```

| Шаг | Открой | Найди ответ на вопрос |
|---|---|---|
| 1 | [Gateway/Program.cs](../src/Shop.Gateway/Program.cs), [appsettings.json](../src/Shop.Gateway/appsettings.json) | как запрос попадает в Ordering и что проверяется по дороге? |
| 2 | [OrderEndpoints.cs](../src/Shop.Ordering/Features/OrderEndpoints.cs), `CreateAsync` | что будет при двойном клике? а если Basket лежит? |
| 3 | [Outbox.cs](../src/Shop.BuildingBlocks/Messaging/Outbox.cs), [OutboxPublisher.cs](../src/Shop.BuildingBlocks/Messaging/OutboxPublisher.cs) | почему нельзя просто вызвать `Publish` после `SaveChanges`? |
| 3а | [Rabbit.cs](../src/Shop.BuildingBlocks/Messaging/Rabbit.cs) | когда сообщение подтверждается, а когда уходит в DLQ? |
| 4 | [StockHandlers.cs](../src/Shop.Catalog/Features/StockHandlers.cs) | как два заказа не продадут последний товар дважды? |
| 5 | [OrderSaga.cs](../src/Shop.Ordering/Features/OrderSaga.cs), [Order.cs](../src/Shop.Ordering/Domain/Order.cs) | что если отмена и ответ об оплате пришли одновременно? |
| 6 | [PaymentHandlers.cs](../src/Shop.Payment/Features/PaymentHandlers.cs), [PaymentGateway.cs](../src/Shop.Payment/Features/PaymentGateway.cs) | почему шлюз вызывается вне транзакции? |
| 7 | [NotificationLog.cs](../src/Shop.Notification/Features/NotificationLog.cs) | почему одно событие получают два сервиса? |
| 8 | [Indexer.cs](../src/Shop.Search/Features/Indexer.cs) | что защищает индекс от устаревших событий? |
| 9 | [StuckOrderSweeper.cs](../src/Shop.Ordering/Features/StuckOrderSweeper.cs) | что происходит, если ответ так и не пришёл? |

## Посмотреть вживую

```bash
docker compose -f infra/docker-compose.yml up -d
./scripts/start.sh
py -3.13 scripts/smoke.py
```

После этого:

* статусы и outbox: `docker exec shopms-postgres-1 psql -U shop -d ordering -c 'select "Status", count(*) from orders group by 1'`;
* очереди и привязки: http://localhost:55673;
* события Kafka: `docker exec shopms-kafka-1 /opt/kafka/bin/kafka-console-consumer.sh --bootstrap-server localhost:9092 --topic order-events --from-beginning --max-messages 5` (в Git Bash сначала `export MSYS_NO_PATHCONV=1`);
* документы поиска: `curl http://localhost:59200/orders/_search?pretty`;
* трассы и логи: http://localhost:18888.
