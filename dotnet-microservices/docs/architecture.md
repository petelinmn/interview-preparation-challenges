# Архитектура

Учебный интернет-магазин на микросервисах. Цель: на одном небольшом, но целостном проекте потрогать то, что встречается на реальных .NET-проектах и на собеседованиях: REST и gRPC, брокеры сообщений, кэш, поиск, согласованность данных без распределённых транзакций, аутентификация, наблюдаемость.

Диаграммы написаны на [Mermaid](https://mermaid.js.org/): GitHub и VS Code (расширение *Markdown Preview Mermaid Support*) рисуют их сами. Источник правды для диаграмм — этот файл; если меняется код, меняй и диаграмму.

## Документация

| Документ | Что внутри |
|---|---|
| этот файл | общая картина, сценарии, данные, эксплуатация |
| [Маршрут чтения кода](code-tour.md) | в каком порядке открывать файлы |
| [Что ломается](failures.md) | сбои, защита от них и слабые места проекта |
| Сервисы | [Gateway](services/gateway.md), [Identity](services/identity.md), [Catalog](services/catalog.md), [Basket](services/basket.md), [Ordering](services/ordering.md), [Payment](services/payment.md), [Search](services/search.md), [Notification](services/notification.md) |
| [Общая библиотека](services/building-blocks.md) | outbox, inbox, брокеры, трассировка |

## 1. Общая картина

Сначала взгляд снаружи (уровень «контекст» модели C4): кто пользуется системой и от чего она зависит.

```mermaid
flowchart LR
    buyer([Покупатель]) -->|"ищет, покупает"| shop["Интернет-магазин"]
    admin([Администратор]) -->|"управляет товарами"| shop
    shop -->|"списывает деньги"| pay["Платёжный шлюз<br/>(в проекте мок)"]
    shop -->|"уведомляет"| mail["Почта<br/>(в проекте лог)"]
```

Теперь внутри (уровень «контейнеры»):

```mermaid
flowchart LR
    client([Клиент: браузер / curl])

    subgraph edge[Вход]
        gw[Gateway<br/>YARP]
    end

    subgraph svc[Сервисы .NET]
        idn[Identity<br/>выдаёт JWT]
        cat[Catalog<br/>товары и остатки]
        bas[Basket<br/>корзина]
        ord[Ordering<br/>заказы, сага]
        pay[Payment<br/>списание]
        srch[Search<br/>поиск товаров и заказов]
        ntf[Notification<br/>уведомления]
    end

    subgraph data[Хранилища и брокеры]
        pg[(PostgreSQL<br/>по базе на сервис)]
        redis[(Redis)]
        rmq{{RabbitMQ}}
        kfk{{Kafka}}
        os[(OpenSearch)]
    end

    client -->|HTTPS + JWT| gw
    gw --> idn
    gw --> cat
    gw --> bas
    gw --> ord
    gw --> srch
    pay -->|HTTP| mock["Мок платёжного шлюза"]

    bas -.gRPC: цены.-> cat
    ord -.gRPC: корзина.-> bas
    ord -.gRPC: цены.-> cat

    idn --- pg
    cat --- pg
    ord --- pg
    pay --- pg
    bas --- redis
    srch --- os

    cat == события товаров ==> kfk
    ord == события заказов ==> kfk
    kfk ==> srch

    ord == команды и ответы саги ==> rmq
    rmq ==> cat
    rmq ==> pay
    rmq ==> ntf
```

Обозначения: сплошная стрелка — синхронный HTTP, пунктир — gRPC (синхронный вызов между сервисами), двойная стрелка — асинхронные сообщения.

## 2. Кто за что отвечает

| Сервис | Ответственность | Хранилище | Как общается |
|---|---|---|---|
| **Gateway** | единая точка входа, маршрутизация, проверка JWT, лимиты запросов | — | HTTP → сервисы |
| **Identity** | регистрация, вход, выпуск JWT | PostgreSQL `identity` | REST |
| **Catalog** | товары, цены, остатки, резерв остатков | PostgreSQL `catalog` | REST + gRPC-сервер; публикует в Kafka; слушает RabbitMQ |
| **Basket** | корзина пользователя | Redis | REST + gRPC-сервер; вызывает Catalog по gRPC |
| **Ordering** | заказ и его статус, координация саги | PostgreSQL `ordering` | REST; gRPC-клиент; RabbitMQ; Kafka |
| **Payment** | списание денег (имитация), идемпотентность | PostgreSQL `payment` | RabbitMQ |
| **Search** | полнотекстовый поиск и фильтры по товарам, поиск заказов | OpenSearch | REST; читает Kafka |
| **Notification** | «письмо» клиенту о результате заказа | — (лог) | читает RabbitMQ |

## 3. Что и зачем использовано

| Технология | Где | Зачем именно она |
|---|---|---|
| **PostgreSQL** | Identity, Catalog, Ordering, Payment | транзакционные данные; своя база на сервис, чужие базы не читаем |
| **gRPC** | Basket↔Catalog, Ordering↔Basket/Catalog | быстрые типизированные синхронные вызовы между своими сервисами, контракт в `.proto` |
| **REST** | снаружи (через Gateway) | понятный клиентам формат, кэш, отладка в браузере |
| **RabbitMQ** | сага заказа, уведомления | команды и ответы «кому-то сделать работу»: маршрутизация, повторные попытки, dead-letter |
| **Kafka** | события товаров и заказов | журнал фактов, который можно перечитать; несколько независимых читателей; порядок внутри партиции |
| **Redis** | корзина, кэш каталога | быстрый доступ по ключу, TTL, атомарные операции |
| **OpenSearch** | поиск | полнотекстовый поиск и фильтры |
| **YARP** | Gateway | обратный прокси на .NET: маршруты из конфигурации |
| **OpenTelemetry** | все сервисы | сквозные трассы, метрики, логи с `traceId` |

### RabbitMQ или Kafka?

Оба нужны намеренно, чтобы почувствовать разницу.

| | RabbitMQ | Kafka |
|---|---|---|
| Модель | очередь: сообщение получает один потребитель и подтверждает (`ack`) | журнал: сообщения лежат, потребители читают со своей позиции (`offset`) |
| После чтения | сообщение удалено | сообщение остаётся (до срока хранения) |
| Порядок | в одной очереди, но теряется при нескольких потребителях | строго внутри партиции (ключ → партиция) |
| Повторное чтение | нет | да: сбросить offset и перестроить индекс с нуля |
| В проекте | **команды** и ответы саги (`ReserveStock`, `ChargePayment`) | **события-факты** (`ProductChanged`, `OrderConfirmed`) для индексации и аналитики |

## 4. Основной сценарий: оформление заказа

Сага с **оркестрацией**: Ordering хранит состояние заказа, отправляет участникам команды и по их ответам выбирает следующий шаг. Catalog и Payment друг о друге не знают. Подробно: [Ordering](services/ordering.md).

```mermaid
sequenceDiagram
    autonumber
    actor U as Клиент
    participant GW as Gateway
    participant O as Ordering
    participant B as Basket
    participant C as Catalog
    participant R as RabbitMQ
    participant P as Payment
    participant N as Notification
    participant K as Kafka

    U->>GW: POST /orders (JWT)
    GW->>O: POST /orders
    O->>B: gRPC GetBasket(userId)
    B-->>O: позиции корзины
    O->>C: gRPC GetProducts(ids)
    C-->>O: актуальные цены
    O->>O: заказ Pending + запись в outbox (одна транзакция)
    O->>B: gRPC ClearBasket(userId)
    O-->>U: 202 Accepted, orderId
    O->>K: order-events: Pending
    O->>R: ReserveStock(orderId, позиции)
    R->>C: ReserveStock
    C->>C: уменьшить остаток (в транзакции)
    C->>R: StockReserved(orderId)
    R->>O: StockReserved
    O->>R: ChargePayment(orderId, сумма)
    R->>P: ChargePayment
    P->>P: списание (идемпотентно по orderId)
    P->>R: PaymentSucceeded(orderId)
    R->>O: PaymentSucceeded
    O->>O: статус Confirmed
    O->>R: OrderConfirmed
    R->>N: OrderConfirmed
    R->>C: OrderConfirmed
    C->>C: списать резерв со склада
    N->>N: «отправить письмо»
    O->>K: order-events: OrderConfirmed
```

### Сбой оплаты и компенсация

Распределённой транзакции нет, поэтому каждое действие, которое можно отменить, имеет **компенсирующее**: резерв остатков снимается.

```mermaid
sequenceDiagram
    autonumber
    participant O as Ordering
    participant R as RabbitMQ
    participant C as Catalog
    participant P as Payment
    participant N as Notification

    O->>R: ChargePayment(orderId)
    R->>P: ChargePayment
    P->>R: PaymentFailed(orderId, причина)
    R->>O: PaymentFailed
    O->>O: статус Failed
    O->>R: ReleaseStock(orderId)
    R->>C: ReleaseStock
    C->>C: вернуть остаток (идемпотентно)
    O->>R: OrderFailed
    R->>N: OrderFailed
```

### Состояния заказа

```mermaid
stateDiagram-v2
    [*] --> Pending: заказ создан
    Pending --> StockReserved: StockReserved
    Pending --> Failed: StockRejected / таймаут
    StockReserved --> Confirmed: PaymentSucceeded
    StockReserved --> Failed: PaymentFailed / таймаут
    Pending --> Cancelled: клиент отменил
    StockReserved --> Cancelled: клиент отменил (резерв снимается)
    Confirmed --> [*]
    Failed --> [*]
    Cancelled --> [*]
```

## 5. Надёжность доставки сообщений

Главная ловушка: записать в БД и отправить в брокер — две разные операции, и между ними процесс может упасть. Решение — **transactional outbox**.

```mermaid
flowchart LR
    subgraph O[Сервис]
        A[Бизнес-операция] -->|одна транзакция| DB[(Таблица данных<br/>+ таблица outbox)]
        W[Фоновый публикатор] -->|читает необработанные| DB
    end
    W -->|публикует| BR{{Брокер}}
    W -->|помечает отправленным| DB
```

Публикатор может отправить сообщение повторно (упал после отправки, до пометки). Поэтому потребители **идемпотентны**: у каждого сообщения есть `MessageId`, обработанные идентификаторы хранятся (таблица `inbox_messages`, у Notification в памяти), повтор пропускается. Вместе это называют «доставка *at-least-once* + идемпотентный потребитель = эффект *exactly-once*».

## 6. Поиск: как данные попадают в OpenSearch

```mermaid
flowchart LR
    adm([Администратор]) -->|PUT /products/id| cat[Catalog]
    cat -->|транзакция| pgc[(catalog DB<br/>+ outbox)]
    cat -->|outbox-публикатор| kp{{Kafka<br/>product-events<br/>3 партиции, ключ = productId}}
    kp -->|consumer group search-indexer| idx[Search: индексатор]
    idx -->|upsert с внешней версией| os[(OpenSearch<br/>индекс products)]
    user([Клиент]) -->|GET /search/products?q=...| api[Search: API]
    api -->|query + фильтры| os
```

Ключ сообщения — `productId`: все изменения одного товара идут в одну партицию и применяются по порядку. Индекс можно **перестроить**, перечитав темы новой consumer group (в пределах срока хранения): в этом главное преимущество Kafka над очередью. Порядок действий: [Search](services/search.md#перестроение-индекса).

## 7. Данные

Каждая база принадлежит одному сервису. Связи между сервисами — по идентификаторам, без внешних ключей.

```mermaid
erDiagram
    PRODUCT {
        uuid id PK
        text sku
        text name
        text description
        numeric price
        int stock
        int reserved
        int version
    }
    STOCK_RESERVATION {
        uuid order_id PK
        uuid product_id PK
        int quantity
    }
    PRODUCT ||--o{ STOCK_RESERVATION : "резервируется"
```

```mermaid
erDiagram
    ORDERS {
        uuid id PK
        uuid user_id
        text status
        numeric total
        timestamptz created_at
    }
    ORDER_ITEMS {
        uuid order_id PK
        uuid product_id PK
        int quantity
        numeric unit_price
    }
    ORDERS ||--|{ ORDER_ITEMS : содержит
```

Служебные таблицы есть в базах `catalog`, `ordering` и `payment`:

```mermaid
erDiagram
    OUTBOX_MESSAGES {
        bigint Id PK
        text Destination "rabbit или kafka"
        text Target "тема Kafka"
        text Key "ключ партиции"
        text Type
        uuid MessageId
        jsonb Payload
        text TraceParent
        timestamptz SentAt "NULL, пока не отправлено"
        int Attempts
    }
    INBOX_MESSAGES {
        uuid MessageId PK
        text Consumer PK
        timestamptz ProcessedAt
    }
```

Остальные хранилища: **Identity** — `users` (id, email, password_hash, roles); **Payment** — `payments` (order_id PK, amount, status) для идемпотентности; **Basket** — Redis, ключ `basket:{userId}` (hash: productId → quantity) с TTL.

## 8. Контракты

* **gRPC** — файлы `.proto` в `src/Shop.BuildingBlocks/Protos`: `catalog.proto` (`GetProducts`), `basket.proto` (`GetBasket`, `ClearBasket`). Меняем только обратно совместимо: новые поля с новыми номерами, старые не переиспользуем.
* **События и команды** — C# `record` в [Messages.cs](../src/Shop.BuildingBlocks/Contracts/Messages.cs), сериализуются в JSON; у каждого `MessageId` и `OccurredAt`.
* **REST** — таблицы методов на страницах сервисов. OpenAPI-документ сервисы пока не отдают.

## 9. Безопасность

```mermaid
sequenceDiagram
    actor U as Клиент
    participant GW as Gateway
    participant I as Identity
    participant S as Сервис (Ordering и др.)

    U->>GW: POST /auth/login (email, пароль)
    GW->>I: POST /auth/login
    I-->>U: JWT (RS256, 15 минут)
    U->>GW: GET /orders + Authorization: Bearer JWT
    GW->>GW: проверка подписи по публичному ключу (из конфигурации)
    GW->>S: тот же запрос с тем же JWT
    S->>S: повторная проверка JWT и ролей
```

Сервисы **не доверяют** одному лишь Gateway: каждый проверяет токен сам (defence in depth). Публичный ключ раздаётся сервисам через конфигурацию (в учебном стенде вшит dev-ключ; в Production сервис без `Jwt:PublicKeyPem` не стартует), поэтому Identity не обязан быть доступен, чтобы проверить токен. Вызовы gRPC между сервисами идут внутри доверенной сети без токена: в боевой системе их защищают mTLS (service mesh) и служебными токенами. Это сознательное упрощение учебного стенда.

## 10. Наблюдаемость

```mermaid
flowchart LR
    subgraph services[Сервисы]
        s1[Gateway]
        s2[Catalog]
        s3[Ordering]
        s4[...]
    end
    services -->|OTLP: трассы, метрики, логи| dash[Aspire Dashboard<br/>:18888]
```

`traceparent` передаётся через HTTP, gRPC и заголовки сообщений, а через outbox переносится в его таблице: [подробности](services/building-blocks.md#трассировка). Проверки здоровья: `/health/live` (процесс жив) и `/health/ready` (доступно хранилище сервиса: PostgreSQL, Redis или OpenSearch; брокеры не проверяются). OpenSearch Dashboards (`:55601`) нужен, чтобы смотреть поисковые индексы.

## 11. Развёртывание

```mermaid
flowchart TB
    subgraph dev[Локальная разработка]
        dc[docker compose: инфраструктура<br/>PostgreSQL, RabbitMQ, Kafka, Redis, OpenSearch]
        ide[Сервисы запускаются из IDE / dotnet run]
    end
    subgraph full[Всё в контейнерах]
        dc2[docker compose: инфраструктура + сервисы]
    end
    subgraph k8s[Kubernetes: kind]
        d1[Deployment на сервис]
        d2[Service + Gateway]
        d3[ConfigMap / Secret]
    end
    dev --> full --> k8s
```

Порты инфраструктуры выбраны нестандартными (чтобы не конфликтовать с локальными базами):

| Компонент | Порт на хосте | Интерфейс |
|---|---|---|
| PostgreSQL | 55432 | `psql -h localhost -p 55432 -U shop` |
| RabbitMQ | 55672 / 55673 | управление: http://localhost:55673 |
| Kafka | 59092 | bootstrap `127.0.0.1:59092` |
| Redis | 56379 | `redis-cli -p 56379` |
| OpenSearch | 59200 | http://localhost:59200 |
| OpenSearch Dashboards | 55601 | http://localhost:55601 |
| Aspire Dashboard | 18888 (UI), 14317 (OTLP) | http://localhost:18888 |

## 12. Решения и компромиссы

| Решение | Почему так | Что бы изменилось в боевой системе |
|---|---|---|
| Одна инстанция PostgreSQL с базами на сервис | экономия ресурсов | отдельные инстансы или схемы с раздельными правами |
| Оркестратор саги написан вручную в Ordering | виден весь механизм | готовая машина состояний (например, MassTransit State Machine) |
| Свой Identity | видно устройство JWT | Keycloak / Entra ID / Duende |
| Один брокер каждого типа, один узел | запуск на ноутбуке | кластер, репликация, `acks=all`, `min.insync.replicas` |
| Outbox в каждом сервисе | гарантия публикации | Debezium (CDC) вместо опроса таблицы |
| Простая имитация оплаты | фокус на интеграции | реальный платёжный шлюз, webhook, сверка |

## 13. Нагрузочное тестирование и моки

Нагрузка проверяет не «быстро ли работает один запрос», а как система ведёт себя при потоке: где первая очередь, что происходит при сбое зависимости, восстанавливается ли она после пика. Внешние системы, которые нельзя или дорого гонять под нагрузкой (платёжный шлюз), заменены **моками** с настраиваемым поведением.

```mermaid
flowchart LR
    k6[k6<br/>сценарии, пороги] -->|HTTP + JWT| gw[Gateway]
    gw --> svc[Сервисы проекта]
    svc --> infra[(PostgreSQL, Redis,<br/>RabbitMQ, Kafka, OpenSearch)]
    svc -->|HTTP| mock[PaymentGateway.Mock<br/>задержка, ошибки, таймауты]
    k6 -.управляет режимом.-> mock
    svc -->|OTLP| dash[Aspire Dashboard]
    k6 -->|summary.json| rep[Отчёт: p95, ошибки, RPS]
```

### Что мокается

| Зависимость | Чем заменена | Зачем |
|---|---|---|
| Внешний платёжный шлюз | сервис `PaymentGateway.Mock` (минимальный ASP.NET) | управляемая задержка и доля ошибок, не платим и не упираемся в чужие лимиты |
| Почтовый шлюз (Notification) | заглушка, пишущая в лог | сообщений много, реальная отправка не нужна |
| Часы | `TimeProvider` (в тестах `FakeTimeProvider`) | таймауты саги и срок токена проверяются без `sleep` |
| Брокеры и БД в модульных тестах | фейки в памяти | быстрые тесты бизнес-логики |
| Брокеры и БД в интеграционных тестах | **настоящие**, из docker compose; изоляция префиксом `t{hex}_` | моки не ловят ошибки маппинга, SQL и сериализации |

Мок шлюза настраивается конфигурацией (секция `Chaos`, переменные окружения вида `Chaos__LatencyMs`) и «ручкой» во время теста:

| Параметр / ручка | По умолчанию | Смысл |
|---|---|---|
| `Chaos:LatencyMs` / `JitterMs` | 80 / 40 | базовая задержка ответа и разброс |
| `Chaos:FailureRate` | 0.02 | доля ответов 503 |
| `Chaos:TimeoutRate` / `TimeoutMs` | 0.01 / 30000 | доля запросов, которые «зависают» на TimeoutMs |
| сумма, оканчивающаяся на 666 копеек | — | всегда отказ «недостаточно средств»: детерминированный отказ для тестов |
| `GET/PUT/DELETE /chaos` | — | прочитать, изменить на лету, сбросить к «идеальному» шлюзу (всё по нулям) |
| `GET /stats` | — | сколько списаний выполнено и одобрено |

Повтор запроса с тем же `Idempotency-Key` возвращает прежний результат, не создавая нового списания: как у настоящих платёжных шлюзов.

### Устойчивость вызова шлюза

Payment вызывает шлюз с таймаутом, повторами и размыкателем цепи (`Microsoft.Extensions.Http.Resilience`). Нагрузочный тест с высокой долей ошибок проверяет, что размыкатель срабатывает и сервис не копит запросы.

```mermaid
sequenceDiagram
    participant P as Payment
    participant R as Resilience pipeline
    participant G as Gateway.Mock

    P->>R: Charge(orderId)
    R->>G: попытка 1 (таймаут 1,5 с)
    G--xR: 503
    R->>R: пауза с джиттером
    R->>G: попытка 2
    G-->>R: 200
    R-->>P: успех
    Note over R,G: после серии ошибок цепь размыкается:<br/>вызовы сразу отклоняются, шлюз не добивают
```

### Сценарии k6

| Сценарий | Профиль | Что проверяет | Порог |
|---|---|---|---|
| `browse` | ramping VUs, до 100 | чтение каталога: кэш в Redis против БД | p95 < 150 мс, ошибок < 0,5 % |
| `search` | constant arrival rate, 100 RPS, 30 с | поиск в OpenSearch (опечатки, префиксы) | p95 < 250 мс, ошибок < 1 % |
| `basket` | ramping VUs, до 80 | запись и чтение корзины в Redis | p95 < 150 мс |
| `checkout` | ramping arrival rate, 5 → 30 заказов/с (`PEAK_RPS`) | сага целиком: gRPC, RabbitMQ, outbox, платёж | p95 `POST /orders` < 400 мс; **все заказы доходят до финального статуса** (> 99,9 %), p95 до финала < 10 с |
| `payment-outage` | 15 заказов/с, 60 с; шлюз отвечает 503 с 15-й по 45-ю секунду | компенсации и размыкатель цепи | ни одного зависшего заказа; затем `check-invariants.sh` |
| `spike` | 10 → 60 заказов/с за 5 с и обратно | восстановление после пика | нет потерь, все заказы доходят до финала |

Пул покупателей создаётся заранее (`setup`): хэширование пароля (PBKDF2) намеренно дорогое, и регистрация на каждой итерации измеряла бы процессор Identity, а не оформление заказа.

Для `checkout` особо важна **проверка инвариантов после теста** (`scripts/check-invariants.sh`): сумма остатков и резервов сходится с подтверждёнными заказами, нет заказов в `Pending`, длина очередей RabbitMQ и lag consumer group Kafka равны нулю. Это отлавливает ошибки, которые не видны по HTTP-метрикам.

### На что смотреть во время теста

```mermaid
flowchart TB
    t[Симптом: растёт p95] --> a{Где очередь?}
    a -->|пул соединений БД| pg[PostgreSQL: pg_stat_activity, блокировки]
    a -->|очередь RabbitMQ растёт| mq[RabbitMQ: потребители медленнее публикации]
    a -->|lag Kafka растёт| kf[Kafka: добавить партиции и потребителей]
    a -->|CPU/GC сервиса| net[.NET: dotnet-counters, аллокации, ThreadPool]
    a -->|мок шлюза медленный| gw[Resilience: таймауты, размыкатель]
```

Запуск (из `dotnet-microservices/`; k6 берётся из образа, ставить не нужно; сервисы стартуют с поднятыми лимитами шлюза: `LOADTEST=1 ./scripts/start.sh`):

```bash
./scripts/k6.sh checkout        # или browse | search | basket | payment-outage | spike
./scripts/check-invariants.sh   # проверки целостности после теста
```
