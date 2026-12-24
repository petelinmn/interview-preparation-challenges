# Урок 10. Индексы и `EXPLAIN`

Время: ~60 минут. Схема и запуск: [README](../README.md). Подробные разборы с замерами времени: [01-explain-indexes.md](../exercises/01-explain-indexes.md), [13-index-types-search.md](../exercises/13-index-types-search.md).

В схеме `shop` только первичные ключи, поэтому все индексы ниже создаются **внутри транзакции с откатом**: база остаётся прежней. В примерах стоит `SET max_parallel_workers_per_gather = 0` (параллельные планы усложняют картину) и `EXPLAIN (COSTS OFF)`: без оценок стоимости читать форму плана проще. Для реальных замеров используй `EXPLAIN (ANALYZE, BUFFERS)`: он **выполняет** запрос (для `UPDATE`/`DELETE` оборачивай в транзакцию с откатом).

## C# → SQL

| .NET | PostgreSQL |
|---|---|
| словарь `Dictionary<K, V>` для поиска за O(1) | индекс B-tree: поиск за O(log n) |
| `[Index]` в модели EF | `CREATE INDEX name ON table (col)` |
| `Stopwatch` / профилировщик | `EXPLAIN ANALYZE` |
| «N+1» запросов | один запрос с `JOIN` + индекс на FK |
| сортировка в памяти `.OrderBy` | индекс по порядку сортировки убирает `Sort` |
| `HashSet<T>` из `Distinct` | `HashAggregate` / `Unique` в плане |

## Главное

**Индекс — отдельная структура, ускоряющая поиск по колонкам ценой места и скорости записи.** Каждая вставка и обновление обновляют все индексы таблицы; лишние индексы вредят. Индексируй под реальные запросы, а не «на всякий случай».

**Первичный ключ и `UNIQUE` создают индекс автоматически. Внешний ключ — нет.** Поэтому `orders(customer_id)` и `order_items(order_id)` в `shop` без индексов, и каждый поиск по ним — полное чтение таблицы.

**Чтение плана снизу вверх, изнутри наружу.** Основные узлы:
* `Seq Scan` — чтение всей таблицы (нормально для малых таблиц и выборок «большая часть строк»);
* `Index Scan` — поиск по индексу и чтение строк из таблицы;
* `Index Only Scan` — всё нужное есть в самом индексе (нужны актуальные карты видимости, то есть `VACUUM`);
* `Bitmap Index Scan` + `Bitmap Heap Scan` — индексом собирают набор страниц, затем читают их по порядку (средняя селективность);
* `Nested Loop`, `Hash Join`, `Merge Join` — алгоритмы соединения; `Sort`, `HashAggregate`, `Limit`.

**В `ANALYZE`-плане сравнивай `rows=` (оценка) с `actual rows=` (факт).** Большая разница значит устаревшую статистику (`ANALYZE`) или коррелированные колонки.

**Составной индекс `(a, b)`** работает для условий по `a` и по `a, b`, но **не** по одному `b`. Порядок колонок: сначала равенства, потом диапазон/сортировка. Индекс `(customer_id, created_at DESC)` отдаёт «последние заказы клиента» без `Sort`.

**Когда индекс не используется:**
* функция над колонкой: `WHERE date(created_at) = ...`, `WHERE lower(email) = ...` (решение: индекс по выражению или условие-диапазон);
* неявное приведение типа колонки;
* шаблон с ведущим `%`: `LIKE '%abc'` (нужен `pg_trgm`/GIN);
* низкая селективность: если условию отвечает полтаблицы, `Seq Scan` быстрее;
* устаревшая статистика; маленькая таблица.

**Частичный индекс** (`WHERE status = 'new'`) мал и быстр для частого узкого условия. **Покрывающий** (`INCLUDE (col)`) даёт `Index Only Scan`. **Индекс по выражению** (`(lower(email))`) обслуживает запросы с тем же выражением. Другие типы: GIN (jsonb, массивы, полнотекст), GiST, BRIN (огромные таблицы, упорядоченные по времени).

**`CREATE INDEX CONCURRENTLY`** строит индекс без блокировки записи (на живой базе); нельзя внутри транзакции, поэтому в примерах обычный `CREATE INDEX`.

## Примеры

Без индекса поиск заказов клиента читает всю таблицу:

```sql
SET max_parallel_workers_per_gather = 0;
EXPLAIN (COSTS OFF)
SELECT * FROM orders WHERE customer_id = 99999;
```

Результат:

```text
           QUERY PLAN
---------------------------------
 Seq Scan on orders
   Filter: (customer_id = 99999)
(2 rows)
```

С индексом на внешний ключ:

```sql
SET max_parallel_workers_per_gather = 0;
BEGIN;
CREATE INDEX tmp_orders_customer ON orders (customer_id);
EXPLAIN (COSTS OFF)
SELECT * FROM orders WHERE customer_id = 99999;
ROLLBACK;
```

Результат:

```text
                   QUERY PLAN
------------------------------------------------
 Bitmap Heap Scan on orders
   Recheck Cond: (customer_id = 99999)
   ->  Bitmap Index Scan on tmp_orders_customer
         Index Cond: (customer_id = 99999)
(4 rows)
```

Составной индекс избавляет от сортировки:

```sql
SET max_parallel_workers_per_gather = 0;
BEGIN;
CREATE INDEX tmp_orders_cust_date ON orders (customer_id, created_at DESC);
EXPLAIN (COSTS OFF)
SELECT id, created_at FROM orders WHERE customer_id = 99999 ORDER BY created_at DESC LIMIT 3;
ROLLBACK;
```

Результат:

```text
                      QUERY PLAN
-------------------------------------------------------
 Limit
   ->  Index Scan using tmp_orders_cust_date on orders
         Index Cond: (customer_id = 99999)
(3 rows)
```

Функция над колонкой отключает индекс по ней:

```sql
SET max_parallel_workers_per_gather = 0;
BEGIN;
CREATE INDEX tmp_orders_created ON orders (created_at);
EXPLAIN (COSTS OFF) SELECT id FROM orders WHERE created_at::date = '2025-03-01';
EXPLAIN (COSTS OFF) SELECT id FROM orders WHERE created_at >= '2025-03-01' AND created_at < '2025-03-02';
ROLLBACK;
```

Результат:

```text
                     QUERY PLAN
-----------------------------------------------------
 Seq Scan on orders
   Filter: ((created_at)::date = '2025-03-01'::date)
(2 rows)

                                                                           QUERY PLAN
----------------------------------------------------------------------------------------------------------------------------------------------------------------
 Bitmap Heap Scan on orders
   Recheck Cond: ((created_at >= '2025-03-01 00:00:00+00'::timestamp with time zone) AND (created_at < '2025-03-02 00:00:00+00'::timestamp with time zone))
   ->  Bitmap Index Scan on tmp_orders_created
         Index Cond: ((created_at >= '2025-03-01 00:00:00+00'::timestamp with time zone) AND (created_at < '2025-03-02 00:00:00+00'::timestamp with time zone))
(4 rows)
```

Фактическое время и страницы: `EXPLAIN (ANALYZE, BUFFERS)` (время на твоей машине будет другим, поэтому здесь запрос не выполняется; смотри форму плана и `Buffers`):

```sql
EXPLAIN (ANALYZE, BUFFERS)
SELECT * FROM orders WHERE customer_id = 42 ORDER BY created_at DESC LIMIT 5;
```

## Упражнения

### 1. Индекс на внешний ключ
Покажи, как меняется план запроса «заказы клиента 99999» до и после индекса на `orders(customer_id)`. Какой узел плана заменился?

<details><summary>Решение</summary>

```sql
SET max_parallel_workers_per_gather = 0;
BEGIN;
EXPLAIN (COSTS OFF) SELECT id, status FROM orders WHERE customer_id = 99999;
CREATE INDEX tmp_orders_customer ON orders (customer_id);
EXPLAIN (COSTS OFF) SELECT id, status FROM orders WHERE customer_id = 99999;
ROLLBACK;
```

Результат:

```text
           QUERY PLAN
---------------------------------
 Seq Scan on orders
   Filter: (customer_id = 99999)
(2 rows)

                   QUERY PLAN
------------------------------------------------
 Bitmap Heap Scan on orders
   Recheck Cond: (customer_id = 99999)
   ->  Bitmap Index Scan on tmp_orders_customer
         Index Cond: (customer_id = 99999)
(4 rows)
```

`Seq Scan` (читает 1 000 000 строк и фильтрует) сменился индексным доступом (`Bitmap Index Scan` либо `Index Scan`) — несколько страниц вместо всей таблицы.
</details>

### 2. «Последние заказы клиента»
Какой индекс нужен запросу `WHERE customer_id = ? ORDER BY created_at DESC LIMIT 5`, чтобы план не содержал узла `Sort`? Проверь планы с индексом по одной колонке и по двум.

<details><summary>Решение</summary>

```sql
SET max_parallel_workers_per_gather = 0;
BEGIN;
CREATE INDEX tmp_a ON orders (customer_id);
EXPLAIN (COSTS OFF) SELECT id FROM orders WHERE customer_id = 1 ORDER BY created_at DESC LIMIT 5;
DROP INDEX tmp_a;
CREATE INDEX tmp_b ON orders (customer_id, created_at DESC);
EXPLAIN (COSTS OFF) SELECT id FROM orders WHERE customer_id = 1 ORDER BY created_at DESC LIMIT 5;
ROLLBACK;
```

Результат:

```text
                    QUERY PLAN
---------------------------------------------------
 Limit
   ->  Sort
         Sort Key: created_at DESC
         ->  Bitmap Heap Scan on orders
               Recheck Cond: (customer_id = 1)
               ->  Bitmap Index Scan on tmp_a
                     Index Cond: (customer_id = 1)
(7 rows)

               QUERY PLAN
----------------------------------------
 Limit
   ->  Index Scan using tmp_b on orders
         Index Cond: (customer_id = 1)
(3 rows)
```

С индексом по `(customer_id)` нужна отдельная сортировка найденных строк (у активного клиента их сотни), а `(customer_id, created_at DESC)` отдаёт строки уже в нужном порядке и `LIMIT` останавливается после первых пяти.
</details>

### 3. Колонка внутри функции
Запрос `WHERE lower(email) = 'user42@example.com'` не использует индекс по `email`. Покажи план до и после индекса по выражению.

<details><summary>Решение</summary>

```sql
SET max_parallel_workers_per_gather = 0;
BEGIN;
CREATE INDEX tmp_email ON customers (email);
EXPLAIN (COSTS OFF) SELECT id FROM customers WHERE lower(email) = 'user42@example.com';
CREATE INDEX tmp_email_lower ON customers (lower(email));
EXPLAIN (COSTS OFF) SELECT id FROM customers WHERE lower(email) = 'user42@example.com';
ROLLBACK;
```

Результат:

```text
                      QUERY PLAN
-------------------------------------------------------
 Seq Scan on customers
   Filter: (lower(email) = 'user42@example.com'::text)
(2 rows)

                           QUERY PLAN
-----------------------------------------------------------------
 Bitmap Heap Scan on customers
   Recheck Cond: (lower(email) = 'user42@example.com'::text)
   ->  Bitmap Index Scan on tmp_email_lower
         Index Cond: (lower(email) = 'user42@example.com'::text)
(4 rows)
```

Индекс по `email` бесполезен для `lower(email)`; нужен индекс по тому же выражению. Альтернатива — хранить почту уже в нижнем регистре.
</details>

### 4. Частичный индекс
Приложение часто спрашивает заказы в статусе `new` конкретного клиента. Создай частичный индекс и сравни его размер с полным индексом по `(customer_id)`.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE INDEX tmp_full ON orders (customer_id);
CREATE INDEX tmp_partial ON orders (customer_id) WHERE status = 'new';
SELECT indexrelid::regclass AS index, pg_size_pretty(pg_relation_size(indexrelid)) AS size
FROM pg_index
WHERE indexrelid IN ('tmp_full'::regclass, 'tmp_partial'::regclass)
ORDER BY 1;
ROLLBACK;
```

Результат:

```text
    index    |  size
-------------+---------
 tmp_full    | 9088 kB
 tmp_partial | 2024 kB
(2 rows)
```

Частичный индекс содержит только строки с `status = 'new'` (около 12% таблицы), поэтому он меньше и дешевле при записи. Запрос должен содержать то же условие `status = 'new'`, иначе планировщик его не применит.
</details>

### 5. Покрывающий индекс
Запрос `SELECT customer_id, total_amount FROM orders WHERE customer_id = 7` читает таблицу. Сделай так, чтобы все нужные колонки брались из индекса.

<details><summary>Решение</summary>

```sql
SET max_parallel_workers_per_gather = 0;
BEGIN;
CREATE INDEX tmp_cover ON orders (customer_id) INCLUDE (total_amount);
EXPLAIN (COSTS OFF) SELECT customer_id, total_amount FROM orders WHERE customer_id = 7;
ROLLBACK;
```

Результат:

```text
                QUERY PLAN
-------------------------------------------
 Index Only Scan using tmp_cover on orders
   Index Cond: (customer_id = 7)
(2 rows)
```

`INCLUDE` кладёт `total_amount` в индекс, не делая его частью ключа поиска, и позволяет `Index Only Scan`. Он эффективен, если таблица недавно проходила `VACUUM` (карта видимости).
</details>

### 6. Какой индекс лишний?
Объясни, чем плох индекс `(customer_id)` рядом с `(customer_id, created_at)` и какой из них обычно можно удалить.

<details><summary>Решение</summary>

Составной индекс `(customer_id, created_at)` обслуживает и условия только по `customer_id` (ведущая колонка), поэтому отдельный `(customer_id)` избыточен: он занимает место и замедляет запись, ничего не давая. Исключения: ключ или условие уникальности, совсем иной тип индекса, или заметно меньший размер при очень узком запросе (редко). Перед удалением проверь статистику использования:

```sql
SELECT relname, indexrelname, idx_scan
FROM pg_stat_user_indexes
WHERE schemaname = 'public' AND relname = 'orders'
ORDER BY indexrelname;
```

Колонка `idx_scan` — сколько раз индекс использовался с момента сброса статистики; нули подозрительны (но учитывай уникальные индексы, нужные для ограничений).
</details>
