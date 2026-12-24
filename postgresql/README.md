# Песочница PostgreSQL: база `shop`

Интернет-магазин для практики JOIN, оконных функций и EXPLAIN. В схеме только первичные ключи: ни вторичных индексов, ни индексов на внешних ключах. Их создаёшь ты.

## Запуск

Нужен Docker. Команды выполняй из папки `postgresql/`.

```bash
docker compose -f database/docker-compose.yml up -d   # контейнер learn-postgres (postgres:17-alpine, пользователь admin)
docker exec learn-postgres psql -U admin -d postgres -c "CREATE DATABASE shop"
docker exec -i learn-postgres psql -U admin -d shop -q < database/init.sql   # ~3-5 мин

docker exec -it learn-postgres psql -U admin -d shop               # работать
```

[database/init.sql](database/init.sql) можно запустить повторно: он удаляет и пересоздаёт таблицы. Данные воспроизводимы (`setseed`).

## Схема

```text
countries 1─* customers 1─* orders 1─* order_items *─1 products *─1 categories (дерево, 3 уровня)
                  │            └─* payments                 └─* reviews *─1 customers
                  └─ referred_by → customers (самоссылка)
employees.manager_id → employees (дерево подчинения)
```

| Таблица | Строк | Особенности |
|---|---|---|
| customers | 100 000 | `referred_by` (самоссылка), `is_vip` ~5% |
| orders | 1 000 000 | статусы перекошены, часть клиентов заказывает намного чаще |
| order_items | ~3 000 000 | 1–5 позиций на заказ, популярные товары перекошены |
| payments | ~860 000 | нет у заказов `new` и у ~2% остальных (антиджойн) |
| products | 10 000 | `attrs jsonb`, `active` |
| reviews | 500 000 | `rating` 1–5 |
| categories | 104 | дерево для рекурсивного CTE |
| employees | 300 | дерево подчинения, `salary`, `department` |

Впервые на SQL? Начни с [учебника для .NET-разработчика](tutorial/README.md): 13 уроков с мини-упражнениями.

## Задания

1. **EXPLAIN.** `EXPLAIN (ANALYZE, BUFFERS)` для заказов клиента 42 с сортировкой по дате. Сейчас Parallel Seq Scan (~50 мс). Какой индекс уберёт и фильтр, и сортировку? Сравни планы до и после.
2. **JOIN + индекс на FK.** Заказы с позициями и товарами для одного клиента. Что выбирает планировщик: Hash Join, Nested Loop или Merge Join? Как меняется план после индекса на `order_items(order_id)`?
3. **Антиджойн.** Заказы без платежа: `NOT EXISTS`, `LEFT JOIN ... IS NULL` и `NOT IN`. Сравни планы и время.
4. **Оконные функции.** Топ-3 товара по выручке в каждой категории (`row_number`, `rank`); нарастающая сумма заказов клиента; разница с предыдущим заказом (`lag`); скользящее среднее за 7 дней.
5. **Рекурсивные CTE.** Все подкатегории категории; цепочка руководителей сотрудника; глубина цепочки `referred_by`.
6. **Составные и частичные индексы.** `WHERE status = 'paid' AND created_at >= ...`: порядок колонок в индексе; частичный индекс `WHERE status = 'new'`; покрывающий индекс (`INCLUDE`) для Index Only Scan.
7. **jsonb.** Товары по `attrs->>'color'`: GIN-индекс против индекса по выражению.
8. **Статистика.** Измени `default_statistics_target` или создай `CREATE STATISTICS` и посмотри, как меняются оценки `rows=` в плане.

Планы, индексы и время до/после для заданий 1–8: [exercises/01-explain-indexes.md](exercises/01-explain-indexes.md).

## Тренировки по темам

Задачи от лёгких к сложным. Решение лежит под спойлером: открывай его только после своей попытки. Файлы 11–15 создают объекты и местами требуют двух сеансов `psql`: правила безопасности в начале каждого файла.

| Файл | Тема | Задач |
|---|---|---|
| [01-explain-indexes.md](exercises/01-explain-indexes.md) | планы, индексы, статистика (разбор заданий выше) | 8 |
| [02-window-functions.md](exercises/02-window-functions.md) | ранги, рамки, `lag`/`lead`, gaps and islands | 13 |
| [03-cte-recursion.md](exercises/03-cte-recursion.md) | цепочки CTE, рекурсия по деревьям и рефералам | 8 |
| [04-aggregates.md](exercises/04-aggregates.md) | `FILTER`, `ROLLUP`/`CUBE`, перцентили, pivot | 7 |
| [05-joins.md](exercises/05-joins.md) | `EXISTS`, `LATERAL`, `DISTINCT ON`, `FULL JOIN`, self-join | 6 |
| [06-subqueries-sets.md](exercises/06-subqueries-sets.md) | подзапросы, `EXCEPT`/`INTERSECT`, ловушки `NOT IN` и `ALL` | 6 |
| [07-jsonb-arrays-dates-text.md](exercises/07-jsonb-arrays-dates-text.md) | `jsonb`, массивы, даты, текст | 5 |
| [08-data-modification.md](exercises/08-data-modification.md) | `UPDATE ... FROM`, upsert, `MERGE`, `DELETE ... RETURNING` | 5 |
| [09-query-rewriting.md](exercises/09-query-rewriting.md) | keyset-пагинация, sargable-условия, `OR` и `UNION` | 3 |
| [10-interview-classics.md](exercises/10-interview-classics.md) | вторая зарплата, дубликаты, медиана, воронка, когорты, «что покупают вместе» | 10 |
| [11-constraints-ddl.md](exercises/11-constraints-ddl.md) | `CHECK`, `ON DELETE`, частичный `UNIQUE`, `EXCLUDE`, `identity`, `NOT VALID`, безопасный `ALTER TABLE` | 10 |
| [12-views-functions-triggers.md](exercises/12-views-functions-triggers.md) | представления, `MATERIALIZED VIEW`, функции, изменчивость, триггеры, процедуры | 10 |
| [13-index-types-search.md](exercises/13-index-types-search.md) | GIN, `pg_trgm`, полнотекстовый поиск, hash, BRIN, `text_pattern_ops`, дубликаты индексов | 9 |
| [14-partitioning-maintenance.md](exercises/14-partitioning-maintenance.md) | секционирование, `VACUUM`, HOT и `fillfactor`, `TRUNCATE`, `CLUSTER`, размеры | 9 |
| [15-transactions-locks.md](exercises/15-transactions-locks.md) | уровни изоляции, потерянное обновление, `SKIP LOCKED`, deadlock, `SERIALIZABLE`, advisory-блокировки | 10 |

## Структура

```text
postgresql/
├── database/
│   ├── docker-compose.yml   контейнер postgres:17-alpine
│   └── init.sql             схема и данные базы shop
└── exercises/               тренировки по темам
```

## Полезные приёмы

```sql
\timing on
EXPLAIN (ANALYZE, BUFFERS, VERBOSE) SELECT ...;     -- реальное выполнение
SET enable_seqscan = off;                            -- посмотреть план без Seq Scan (только для опытов)
SELECT pg_size_pretty(pg_relation_size('индекс'));   -- размер индекса
SELECT relname, seq_scan, idx_scan FROM pg_stat_user_tables;
DROP INDEX имя;                                      -- вернуть как было
```

Читать план по шагам: снизу вверх и справа налево. Сравнивай `rows=` оценки и факт, смотри `Buffers: shared hit/read` и `Rows Removed by Filter`.

