# Учебный проект: интернет-магазин на микросервисах (.NET)

Большой практический проект для .NET-разработчика: восемь сервисов, PostgreSQL, gRPC, RabbitMQ, Kafka, Redis, OpenSearch, API Gateway, JWT, OpenTelemetry и нагрузочные тесты с моками. Цель — не «ещё один CRUD», а понять, **как части системы работают вместе и что ломается**.

**Начни с [docs/architecture.md](docs/architecture.md)**: там схемы всей системы, сценарий оформления заказа с компенсациями, потоки данных, модель данных, безопасность, наблюдаемость и нагрузочное тестирование. Диаграммы написаны на Mermaid и рисуются на GitHub и в VS Code.

Дальше: [маршрут чтения кода](docs/code-tour.md), [что ломается](docs/failures.md) и страницы сервисов: [Gateway](docs/services/gateway.md), [Identity](docs/services/identity.md), [Catalog](docs/services/catalog.md), [Basket](docs/services/basket.md), [Ordering](docs/services/ordering.md), [Payment](docs/services/payment.md), [Search](docs/services/search.md), [Notification](docs/services/notification.md), [общая библиотека](docs/services/building-blocks.md).

## Состав

Всё реализовано и проверено тестами (161 модульный, 118 интеграционных) и нагрузочными сценариями k6.

| Часть | Что внутри |
|---|---|
| [infra/](infra/docker-compose.yml) | PostgreSQL, RabbitMQ, Kafka (+темы), Redis, OpenSearch (+Dashboards), Aspire Dashboard |
| [docs/](docs/architecture.md) | архитектура, сервисы, сбои, маршрут чтения кода |
| `src/Shop.BuildingBlocks` | контракты (`.proto`, сообщения), outbox/inbox, RabbitMQ/Kafka, JWT, наблюдаемость, Redis |
| `src/Shop.Identity` | регистрация, вход, PBKDF2, JWT RS256, роли |
| `src/Shop.Gateway` | YARP: маршруты, проверка JWT, лимиты запросов |
| `src/Shop.Catalog` | товары, остатки, кэш в Redis, gRPC-сервер, события в Kafka |
| `src/Shop.Basket` | корзина в Redis, gRPC-сервер и клиент каталога |
| `src/Shop.Ordering`, `Shop.Payment`, `Shop.Notification` | сага заказа, outbox, идемпотентные потребители RabbitMQ |
| `src/Shop.Search` | Kafka → OpenSearch, поиск товаров и своих заказов |
| `src/Shop.PaymentGateway.Mock` | мок внешнего платёжного шлюза с управляемым «хаосом» |
| [tests/](tests) | `Shop.UnitTests` (без инфраструктуры), `Shop.IntegrationTests` (настоящие брокеры и БД) |
| [loadtests/](loadtests) | сценарии k6, [scripts/](scripts): запуск, инварианты, сквозная проверка |
| [deploy/](deploy) | compose для сервисов, манифесты Kubernetes (Kustomize), [Dockerfile](Dockerfile) |

## Дорожная карта обучения

Проект построен по этапам; если хочешь собрать его сам, идти лучше по порядку: следующий этап опирается на предыдущий. Готовый эталон лежит в `src/`.

```mermaid
flowchart LR
    e0[Этап 0<br/>инфраструктура<br/>и документация] --> e1[Этап 1<br/>Catalog:<br/>PostgreSQL, gRPC, Kafka]
    e1 --> e2[Этап 2<br/>Basket: Redis,<br/>gRPC-клиент]
    e2 --> e3[Этап 3<br/>Ordering: сага,<br/>RabbitMQ, outbox]
    e3 --> e4[Этап 4<br/>Search:<br/>Kafka → OpenSearch]
    e4 --> e5[Этап 5<br/>Identity + Gateway]
    e5 --> e6[Этап 6<br/>наблюдаемость,<br/>моки, нагрузка]
    e6 --> e7[Этап 7<br/>Docker, Kubernetes]
```

| Этап | Чему учимся | Проверка |
|---|---|---|
| 0 | поднять инфраструктуру, прочитать архитектуру | `docker compose ps`: все сервисы `healthy` |
| 1 | EF Core + PostgreSQL, gRPC-сервер, outbox, продюсер Kafka | `dotnet test --filter CatalogTests`; товар из REST виден в теме `product-events` |
| 2 | Redis как хранилище и кэш, TTL, gRPC между сервисами | `--filter BasketTests` |
| 3 | сага, команды и события RabbitMQ, идемпотентные потребители, компенсации | `--filter "OrderingTests|SagaTests"`: заказ доходит до `Confirmed`, при сбое оплаты остатки возвращаются |
| 4 | консьюмер Kafka, внешняя версия документа, анализаторы, фильтры | `--filter SearchTests`; индекс пересобирается новой группой потребителей |
| 5 | JWT, YARP, лимиты запросов | `--filter "IdentityTests|GatewayTests"`: без токена `401`, чужой заказ недоступен |
| 6 | OpenTelemetry, health checks, мок шлюза, Polly, k6 | `./scripts/k6.sh checkout`, затем `./scripts/check-invariants.sh` |
| 7 | контейнеры, Kubernetes | `docker compose ... up`, `py -3.13 scripts/smoke.py`; `kubectl kustomize deploy/k8s` |

## Быстрый старт (этап 0)

Нужны Docker и .NET 10 SDK. Из этой папки:

```bash
docker compose -f infra/docker-compose.yml up -d
docker compose -f infra/docker-compose.yml ps        # все сервисы Up/healthy; kafka-init завершается (Exited 0) — так и задумано
```

| Что | Адрес |
|---|---|
| RabbitMQ: управление | http://localhost:55673 (`shop` / `shop_pwd`) |
| OpenSearch Dashboards | http://localhost:55601 |
| Aspire Dashboard (трассы и метрики) | http://localhost:18888 |
| OpenSearch API | http://localhost:59200 |
| PostgreSQL | `psql -h localhost -p 55432 -U shop -d catalog` (пароль `shop_pwd`) |
| Kafka | `127.0.0.1:59092` |
| Redis | `redis-cli -p 56379` |

Проверка, что всё на месте:

```bash
docker exec shopms-redis-1 redis-cli ping                                   # PONG
docker exec shopms-postgres-1 psql -U shop -c '\l'                          # базы identity, catalog, ordering, payment
docker exec shopms-kafka-1 /opt/kafka/bin/kafka-topics.sh --bootstrap-server localhost:9092 --list   # order-events, product-events
curl http://localhost:59200                                                 # версия OpenSearch
```

В Git Bash перед `docker exec ... /opt/...` добавь `MSYS_NO_PATHCONV=1`, иначе путь превратится в путь Windows.

Остановить: `docker compose -f infra/docker-compose.yml down` (данные сохраняются), с `-v` — удалить и данные.

Нужно около 3 ГБ памяти. Пароли учебные, порты открыты только на `127.0.0.1`, защита OpenSearch отключена: **не используй эту конфигурацию вне учебной среды**.

## Запуск сервисов

Три способа, от простого к «как в бою».

**1. Локально, без Docker для сервисов** (удобно разрабатывать и отлаживать):

```bash
docker compose -f infra/docker-compose.yml up -d     # инфраструктура
./scripts/start.sh                                   # собрать и запустить все 9 процессов, дождаться готовности
py -3.13 scripts/smoke.py                            # сквозная проверка через шлюз
./scripts/stop.sh                                    # остановить только запущенное start.sh
```

Шлюз: `http://127.0.0.1:5000`, маршруты `/api/auth`, `/api/products`, `/api/basket`, `/api/orders`, `/api/search`. Администратор для учебного стенда: `admin@shop.local` / `admin-dev-password` (создаётся при старте Identity из конфигурации; в настоящем окружении пароль берут из секретов).

Порты: gateway 5000, identity 5001, catalog 5002 (+gRPC 5012), basket 5003 (+gRPC 5013), ordering 5004, payment 5005, notification 5006, search 5007, мок шлюза 5008. Логи: `.run/<сервис>.log`.

**2. Всё в контейнерах:**

```bash
docker compose -f infra/docker-compose.yml -f deploy/compose.services.yml up -d --build
```

Наружу опубликован только шлюз (`localhost:5000`): так и должно быть. Остановить сервисы, не трогая инфраструктуру: `docker compose -f infra/docker-compose.yml -f deploy/compose.services.yml rm -sf identity catalog basket ordering payment notification search payment-mock gateway`.

**3. Kubernetes:** манифесты в [deploy/k8s](deploy/k8s) (Kustomize): Deployments с пробами и ресурсами, Services, ConfigMap, Ingress, HPA, PodDisruptionBudget. Проверка без кластера: `kubectl kustomize deploy/k8s | kubectl apply --dry-run=client --validate=false -f -`. Инфраструктуру (PostgreSQL, RabbitMQ, Kafka, Redis, OpenSearch) в кластер эти манифесты не ставят: в боевой системе её берут управляемой, а адреса задаются в `config.yaml`. Образы собираются [Dockerfile](Dockerfile): `docker build --build-arg SERVICE=Catalog -t shop/catalog .`.

Если стенд RabbitMQ создан старой версией проекта и в логах `PRECONDITION_FAILED`, один раз [пересоздай очереди](docs/services/building-blocks.md#топология-rabbitmq).

## Тесты

```bash
dotnet test tests/Shop.UnitTests                # 161 тест, несколько секунд, инфраструктура не нужна
docker compose -f infra/docker-compose.yml up -d
dotnet test tests/Shop.IntegrationTests         # 118 тестов, около полутора минут
```

Интеграционные тесты запускают **настоящие сервисы** в памяти (`WebApplicationFactory`) против **настоящих** PostgreSQL, RabbitMQ, Kafka, Redis и OpenSearch из compose. Не Testcontainers: инфраструктура уже поднята, и тесты не тратят время на запуск контейнеров. Изоляция достигается префиксом: каждый класс тестов получает уникальный `t{8 hex}_`, под которым создаются его базы (`catalog_<id>`), очереди, темы и индексы; по окончании всё удаляется. Поэтому тесты безопасно идут параллельно и не мешают работающему стенду.

Что покрыто: бизнес-правила (модульные); REST и gRPC каждого сервиса; кэш и инвалидация; outbox и повторная доставка; идемпотентность потребителей (дубль сообщения, тот же факт с новым `MessageId`); отравленное сообщение уходит в dead-letter очередь; сага целиком (успех, отказ оплаты, падение шлюза, отмена во время оплаты, гонка за последний товар); зависшие заказы; поиск (опечатки, префиксы, фильтры, пагинация, устаревшие версии, пересборка индекса из Kafka); токены и роли; маршрутизация, `401`, лимиты шлюза.

## Нагрузочное тестирование

k6 берётся из образа `grafana/k6`, ставить его не нужно. Поднять сервисы с повышенными лимитами шлюза (иначе k6 упрётся в `429`):

```bash
LOADTEST=1 ./scripts/start.sh
./scripts/k6.sh browse            # чтение каталога (кэш Redis)
./scripts/k6.sh search            # поиск, 100 запросов/с
./scripts/k6.sh basket            # корзина
./scripts/k6.sh checkout          # заказ целиком: сага до финального статуса
./scripts/k6.sh payment-outage    # шлюз платежей «падает» на 30 с посреди нагрузки
./scripts/k6.sh spike             # скачок нагрузки x6
./scripts/check-invariants.sh     # после теста: нет зависших заказов, очереди пусты, остатки сходятся, нет двойных списаний
```

Сценарии, пороги и методику см. в [docs/architecture.md](docs/architecture.md#13-нагрузочное-тестирование-и-моки). Результаты каждого прогона сохраняются в `loadtests/results/` (в git не попадают).

### Что показал реальный прогон

Нагрузка нашла три настоящие проблемы, исправленные в коде (это лучший пример того, зачем она нужна):

| Симптом | Причина | Исправление |
|---|---|---|
| заказы застревали в `Pending` на десятки секунд, очереди пусты | outbox публиковал сообщения строго по одному, ожидая подтверждение брокера на каждое; потребитель RabbitMQ обрабатывал по одному сообщению | публикация пачки параллельно, `consumerDispatchConcurrency = prefetch` |
| `500` на регистрации, `too many clients already` | пул Npgsql по умолчанию 100 соединений на процесс × 5 сервисов > `max_connections` | пул 30 на сервис, `max_connections=300` |
| индексатор Search отставал на тысячи сообщений | коммит смещения Kafka синхронно на каждое сообщение | фоновый коммит раз в секунду после успешной обработки |

Эталонные цифры на ноутбуке разработчика (все процессы, брокеры и k6 на одной машине, поэтому важен порядок, а не абсолют): `browse` p95 68 мс при 1650 запросов/с; `basket` p95 80 мс; `checkout` p95 создания заказа 220 мс, **все** 829 заказов дошли до `Confirmed`, p95 до финального статуса 6,4 с; `payment-outage` 504 заказа завершились отказом, резервы возвращены, инварианты сошлись; `spike` (60 заказов/с при пропускной способности ~17/с) очередь рассосалась без потерь, но p95 до финального статуса вырос до 28 с: это ожидаемо для асинхронной системы, узкое место видно в Aspire Dashboard.

## Глоссарий

| Термин | Коротко |
|---|---|
| Database per service | у сервиса своя база, чужую не читают |
| Сага | цепочка локальных транзакций с компенсациями вместо распределённой транзакции |
| Outbox | запись события в ту же транзакцию, что и данные; отдельный процесс публикует его в брокер |
| Inbox / идемпотентность | потребитель помнит обработанные сообщения и пропускает повторы |
| At-least-once | сообщение доставляется минимум один раз, возможны дубли |
| Consumer group | группа потребителей Kafka, делящих партиции; у группы своя позиция (offset) |
| Consumer lag | на сколько сообщений группа отстаёт от конца журнала |
| Dead-letter queue | очередь для сообщений, которые не удалось обработать |
| Circuit breaker | размыкатель: после серии ошибок перестаёт звать сбойную зависимость |
| Публичный ключ JWT | сервисы проверяют подпись токена Identity сами, по публичному ключу из конфигурации, без обращения к Identity |
