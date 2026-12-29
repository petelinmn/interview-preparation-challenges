# Notification: уведомления

Конечный участник: слушает итоги заказов и «отправляет письмо», то есть пишет в лог. Ничего не публикует.

| | |
|---|---|
| Порт | 5006 (наружу через Gateway не выведен) |
| Хранилище | память процесса, последние 1000 уведомлений |
| Очередь RabbitMQ | `notification`: `OrderConfirmed`, `OrderFailed` |
| API | `GET /notifications`: свои уведомления, нужен JWT |

```mermaid
flowchart LR
    ord[Ordering] -->|outbox| ex{{"Обменник shop (topic)"}}
    ex -->|OrderConfirmed| qc[["очередь catalog"]]
    ex -->|OrderConfirmed| qn[["очередь notification"]]
    ex -->|OrderFailed| qn
    qn --> n["Notification<br/>NotificationLog"]
```

Одно событие `OrderConfirmed` получают два сервиса, потому что у каждого **своя очередь**, привязанная к тому же ключу маршрутизации. Добавить третьего получателя можно, не меняя Ordering.

## Идемпотентность без базы

Повторы отсекаются по `MessageId` в `HashSet`. Перезапуск обнуляет и список, и журнал, поэтому после рестарта возможно повторное письмо. Боевой вариант: inbox в базе и идемпотентный ключ у почтового провайдера.

## Код и тесты

[NotificationLog](../../src/Shop.Notification/Features/NotificationLog.cs). Тесты: [NotificationLogTests](../../tests/Shop.UnitTests/Notification/NotificationLogTests.cs), [SagaTests](../../tests/Shop.IntegrationTests/Saga/SagaTests.cs).
