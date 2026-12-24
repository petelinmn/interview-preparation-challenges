# Секционирование и обслуживание

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

**Правила безопасности.** Все объекты созданы с префиксом `tmp_` и в конце задачи удаляются `DROP TABLE`: это обычные, а не временные таблицы (иначе нельзя наблюдать `pg_stat_user_tables` и работу `VACUUM`). Задачи 3–6 продолжают один сеанс из задачи 2: копия `tmp_orders_p` создаётся один раз (около 20–30 секунд, миллион строк), удалить её надо в конце задачи 6. Для опытов с `VACUUM` автовакуум на копиях выключен (`autovacuum_enabled = false`), иначе он вмешается в числа. Размеры зависят от платформы; ориентируйся на порядок.

### 1. Где лежат гигабайты
Сколько занимают таблица `orders` (куча и индексы отдельно), её оценка числа строк в каталоге и три самые большие таблицы базы? Почему `count(*)` не нужен, чтобы узнать «примерно сколько строк»? Есть ли у `products` TOAST-данные?

<details><summary>Решение</summary>

```sql
SELECT pg_size_pretty(pg_relation_size('orders'))       AS heap,
       pg_size_pretty(pg_indexes_size('orders'))        AS idx,
       pg_size_pretty(pg_total_relation_size('orders')) AS total;

SELECT relname, reltuples::bigint, relpages FROM pg_class
WHERE relname IN ('orders', 'order_items', 'customers') ORDER BY 1;

SELECT relname, pg_size_pretty(pg_total_relation_size(oid))
FROM pg_class WHERE relkind = 'r' AND relnamespace = 'public'::regnamespace
ORDER BY pg_total_relation_size(oid) DESC LIMIT 3;

SELECT pg_size_pretty(pg_relation_size(reltoastrelid)) FROM pg_class WHERE relname = 'products';
```
Проверь себя: куча 134 МБ, индексы 43 МБ, всего 177 МБ; в каталоге `orders` 1000000 строк и 17211 страниц, `order_items` 3002264 и 38222, `customers` 100000 и 1150; самые большие — `order_items` (427 МБ), `orders` (177 МБ), `payments` (72 МБ); TOAST у `products` пуст (`0 bytes`): значения `jsonb` короткие и не выносятся из строки. `pg_total_relation_size` включает индексы и TOAST, `pg_relation_size` только основной файл. `reltuples` обновляют `VACUUM`, `ANALYZE` и `CREATE INDEX`; это оценка из статистики, бесплатная и годная для порядков, но не точная после больших изменений.
</details>

### 2. Секционирование по месяцам и отсечение секций
Создай копию заказов `tmp_orders_p`, секционированную по диапазону `created_at`: по одной секции на каждый месяц 2023–2025 годов. Заполни её из `orders`. Сколько секций получилось, сколько заказов в мае и июне 2024? Какие секции читает запрос за май 2024? А запрос за период 15 мая – 15 июня?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_orders_p (LIKE orders) PARTITION BY RANGE (created_at);
DO $$
DECLARE m date;
BEGIN
    FOR m IN SELECT generate_series(date '2023-01-01', date '2025-12-01', interval '1 month')::date LOOP
        EXECUTE format('CREATE TABLE %I PARTITION OF tmp_orders_p FOR VALUES FROM (%L) TO (%L)',
                       'tmp_orders_p_' || to_char(m, 'YYYY_MM'), m, (m + interval '1 month')::date);
    END LOOP;
END $$;
INSERT INTO tmp_orders_p SELECT * FROM orders;     -- INSERT 0 1000000
ANALYZE tmp_orders_p;

SELECT count(*) FROM pg_inherits WHERE inhparent = 'tmp_orders_p'::regclass;      -- 36

SELECT tableoid::regclass AS part, count(*) FROM tmp_orders_p
WHERE created_at >= '2024-05-01' AND created_at < '2024-07-01' GROUP BY 1 ORDER BY 1;

EXPLAIN (COSTS OFF) SELECT count(*) FROM tmp_orders_p
WHERE created_at >= '2024-05-01' AND created_at < '2024-06-01';
-- Aggregate -> Seq Scan on tmp_orders_p_2024_05
EXPLAIN (COSTS OFF) SELECT count(*) FROM tmp_orders_p
WHERE created_at >= '2024-05-15' AND created_at < '2024-06-15';
-- Append -> Seq Scan on tmp_orders_p_2024_05, Seq Scan on tmp_orders_p_2024_06
```
Проверь себя: 36 секций; май 2024 — 28347 заказов (`tmp_orders_p_2024_05`), июнь — 27189; первый запрос читает одну секцию (`Aggregate -> Seq Scan on tmp_orders_p_2024_05`), второй две (`Append` из `2024_05` и `2024_06`). Это **отсечение секций** (partition pruning): планировщик по условию на ключ секционирования выбрасывает лишние. `tableoid::regclass` показывает, в какой секции лежит строка. Секционирование не ускоряет произвольные запросы, оно нужно для удаления старого (`DETACH`/`DROP`), параллелизма обслуживания и локальности. Таблицу не удаляй: она нужна в задачах 3–6.
</details>

### 3. Что ломает отсечение
На `tmp_orders_p` сравни планы запросов: `WHERE date_trunc('month', created_at) = '2024-05-01'`, `WHERE customer_id = 5` и `WHERE created_at >= now() - interval '30 days'`. Какие секции читает каждый и почему?

<details><summary>Решение</summary>

```sql
EXPLAIN (COSTS OFF) SELECT count(*) FROM tmp_orders_p
WHERE date_trunc('month', created_at) = '2024-05-01';
-- Parallel Append: Parallel Seq Scan по всем 36 секциям

EXPLAIN (COSTS OFF) SELECT count(*) FROM tmp_orders_p WHERE customer_id = 5;
-- Parallel Append: все 36 секций

EXPLAIN (COSTS OFF) SELECT count(*) FROM tmp_orders_p WHERE created_at >= now() - interval '30 days';
-- Parallel Append ... Subplans Removed: N
```
Проверь себя: первые два плана содержат по 36 `Parallel Seq Scan`, третий показывает строку `Subplans Removed` (отсечение во время выполнения; число зависит от даты запуска: данные кончаются декабрём 2025, на дату проверки убрались все 36). Отсекать можно только по условию, где ключ секционирования стоит «голым»: функция над ключом (`date_trunc(...)`) прячет его от планировщика, поэтому перепиши как диапазон (`created_at >= '2024-05-01' AND created_at < '2024-06-01'`). Условие по другому столбцу (`customer_id`) не отсекает ничего: нужен индекс на каждой секции. `now()` не константа на момент планирования, поэтому отсечение происходит при запуске запроса, а не при планировании.
</details>

### 4. Первичный ключ, DEFAULT-секция и строка без секции
Попробуй добавить к `tmp_orders_p` первичный ключ `(id)`. Затем вставь заказ с датой `2030-01-01`. Как сделать, чтобы такие строки не отклонялись?

<details><summary>Решение</summary>

```sql
ALTER TABLE tmp_orders_p ADD PRIMARY KEY (id);
-- ERROR: unique constraint on partitioned table must include all partitioning columns
-- DETAIL: PRIMARY KEY constraint on table "tmp_orders_p" lacks column "created_at" which is part of the partition key.

ALTER TABLE tmp_orders_p ADD PRIMARY KEY (id, created_at);        -- ok

INSERT INTO tmp_orders_p VALUES (5000001, 1, 'new', '2030-01-01', NULL, 1);
-- ERROR: no partition of relation "tmp_orders_p" found for row
-- DETAIL: Partition key of the failing row contains (created_at) = (2030-01-01 00:00:00+00).

CREATE TABLE tmp_orders_def PARTITION OF tmp_orders_p DEFAULT;
INSERT INTO tmp_orders_p VALUES (5000001, 1, 'new', '2030-01-01', NULL, 1);   -- INSERT 0 1
SELECT tableoid::regclass, count(*) FROM tmp_orders_p WHERE created_at >= '2026-01-01' GROUP BY 1;
-- tmp_orders_def | 1

DELETE FROM tmp_orders_p WHERE id >= 5000001;
DROP TABLE tmp_orders_def;
```
Проверь себя: ключ `(id)` отклонён, `(id, created_at)` принят; без `DEFAULT`-секции вставка падает с `no partition of relation ... found for row`, с ней строка попадает в `tmp_orders_def`. Уникальность в PostgreSQL проверяется внутри каждой секции, поэтому любой `PRIMARY KEY` и `UNIQUE` обязан включать все столбцы ключа секционирования; глобальной уникальности по `id` одним индексом не получить. `DEFAULT`-секция страхует от потери данных, но создание новой секции потом проверяет, нет ли в `DEFAULT` подходящих строк (и сканирует её), поэтому следи, чтобы она оставалась пустой.
</details>

### 5. Отсоединить старую секцию и вернуть
Отсоедини секцию января 2023 (`DETACH`), проверь, сколько строк осталось в `tmp_orders_p` и в отсоединённой таблице, покажи, что запрос за ранний период перестал её читать. Потом верни её обратно (`ATTACH`). Что будет, если в таблице есть строка вне диапазона?

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM tmp_orders_p;                                    -- 1000000
ALTER TABLE tmp_orders_p DETACH PARTITION tmp_orders_p_2023_01;
SELECT count(*) FROM tmp_orders_p;                                    -- 971711
SELECT count(*) FROM tmp_orders_p_2023_01;                            -- 28289  (теперь обычная таблица)
EXPLAIN (COSTS OFF) SELECT count(*) FROM tmp_orders_p WHERE created_at < '2023-03-01';
-- Aggregate -> Seq Scan on tmp_orders_p_2023_02

INSERT INTO tmp_orders_p_2023_01 VALUES (5000003, 1, 'new', '2023-06-01', NULL, 1);
ALTER TABLE tmp_orders_p ATTACH PARTITION tmp_orders_p_2023_01
    FOR VALUES FROM ('2023-01-01') TO ('2023-02-01');
-- ERROR: partition constraint of relation "tmp_orders_p_2023_01" is violated by some row

DELETE FROM tmp_orders_p_2023_01 WHERE id = 5000003;
ALTER TABLE tmp_orders_p ATTACH PARTITION tmp_orders_p_2023_01
    FOR VALUES FROM ('2023-01-01') TO ('2023-02-01');
SELECT count(*) FROM tmp_orders_p;                                    -- 1000000
```
Проверь себя: 1000000 → 971711 после отсоединения, 28289 строк остались в самостоятельной таблице; запрос за период до марта 2023 читает только `2023_02`; присоединение с чужой строкой падает на `partition constraint ... is violated`. `DETACH` мгновенно «удаляет» месяц из основной таблицы без `DELETE` и раздувания: отсоединённую таблицу архивируют или удаляют (`DROP TABLE`). `ATTACH` сканирует таблицу ради проверки диапазона; чтобы не сканировать, заранее добавь `CHECK`-ограничение, совпадающее с границами. `DETACH PARTITION ... CONCURRENTLY` не блокирует чтение.
</details>

### 6. Мёртвые строки, VACUUM и VACUUM FULL
Скопируй 200000 заказов в `tmp_v` (автовакуум выключен). Обнови все строки, посмотри размер и число мёртвых строк, выполни `VACUUM`, обнови всё ещё раз, затем `VACUUM FULL`. Как менялся размер файла и почему?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_v WITH (autovacuum_enabled = false)
AS SELECT id, status, total_amount FROM orders WHERE id <= 200000;
ALTER TABLE tmp_v ADD PRIMARY KEY (id);
SELECT pg_size_pretty(pg_relation_size('tmp_v'));                       -- 10 MB

UPDATE tmp_v SET total_amount = total_amount + 1;
SELECT pg_stat_force_next_flush();
SELECT pg_size_pretty(pg_relation_size('tmp_v')), n_live_tup, n_dead_tup
FROM pg_stat_user_tables WHERE relname = 'tmp_v';                       -- 20 MB, 200000, 200000

VACUUM tmp_v;
SELECT pg_stat_force_next_flush();
SELECT pg_size_pretty(pg_relation_size('tmp_v')), n_live_tup, n_dead_tup
FROM pg_stat_user_tables WHERE relname = 'tmp_v';                       -- 20 MB, 200000, 0

UPDATE tmp_v SET total_amount = total_amount + 1;
SELECT pg_size_pretty(pg_relation_size('tmp_v'));                       -- 20 MB (не вырос)

VACUUM FULL tmp_v;
SELECT pg_size_pretty(pg_relation_size('tmp_v'));                       -- 9816 kB

DROP TABLE tmp_v;
```
Проверь себя: 10 МБ → после `UPDATE` 20 МБ и 200000 мёртвых строк → после `VACUUM` по-прежнему 20 МБ, мёртвых 0 → второй `UPDATE` не увеличил файл → `VACUUM FULL` вернул 9816 КБ. В MVCC `UPDATE` пишет новую версию строки, старая остаётся «мёртвой» до очистки. Обычный `VACUUM` не возвращает место ОС, а помечает его пригодным для повторного использования внутри таблицы (поэтому второй `UPDATE` лёг в освобождённое место); он не блокирует чтение и запись. `VACUUM FULL` переписывает таблицу целиком под `ACCESS EXCLUSIVE`: на живой базе вместо него применяют `pg_repack` и подобное. `pg_stat_force_next_flush()` (PostgreSQL 15+) нужен только в учебном сеансе, чтобы статистика появилась сразу.
</details>

### 7. HOT-обновления и fillfactor
Скопируй 100000 заказов в `tmp_h` с первичным ключом и индексом по `status`. Обнови не индексированный столбец `total_amount` у всех строк и посмотри `n_tup_hot_upd`. Потом обнови `status` у половины строк. Повтори первый опыт на таблице с `fillfactor = 70`. Что такое HOT и от чего он зависит?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_h WITH (autovacuum_enabled = false)
AS SELECT id, status, total_amount FROM orders WHERE id <= 100000;
ALTER TABLE tmp_h ADD PRIMARY KEY (id);
CREATE INDEX tmp_h_status ON tmp_h (status);

UPDATE tmp_h SET total_amount = total_amount + 1;                  -- не индексированный столбец
SELECT pg_stat_force_next_flush();
SELECT n_tup_upd, n_tup_hot_upd FROM pg_stat_user_tables WHERE relname = 'tmp_h';   -- 100000, 47

UPDATE tmp_h SET status = 'x' WHERE id <= 50000;                   -- индексированный столбец
SELECT pg_stat_force_next_flush();
SELECT n_tup_upd, n_tup_hot_upd FROM pg_stat_user_tables WHERE relname = 'tmp_h';   -- 150000, 47

DROP TABLE tmp_h;
CREATE TABLE tmp_h WITH (autovacuum_enabled = false, fillfactor = 70)
AS SELECT id, status, total_amount FROM orders WHERE id <= 100000;
ALTER TABLE tmp_h ADD PRIMARY KEY (id);
CREATE INDEX tmp_h_status ON tmp_h (status);
UPDATE tmp_h SET total_amount = total_amount + 1;
SELECT pg_stat_force_next_flush();
SELECT n_tup_upd, n_tup_hot_upd, pg_size_pretty(pg_relation_size('tmp_h'))
FROM pg_stat_user_tables WHERE relname = 'tmp_h';                  -- 100000, 43767, 11 MB
DROP TABLE tmp_h;
```
Проверь себя: при `fillfactor = 100` из 100000 обновлений только 47 HOT, обновление индексированного `status` не дало ни одного HOT, при `fillfactor = 70` HOT-обновлений 43767, размер таблицы 11 МБ. **HOT** (Heap-Only Tuple) — новая версия строки остаётся в той же странице и индексы не обновляются, что дешевле и разгружает `VACUUM`. Условия: ни один индексированный столбец не изменился и в странице есть свободное место. Полные страницы (`fillfactor = 100`) HOT почти не допускают; запас `fillfactor` 70–90 платит местом за скорость на таблицах с частыми обновлениями.
</details>

### 8. DELETE против TRUNCATE
Скопируй 500000 позиций `order_items` в `tmp_t`. Удали половину (`id % 2 = 0`), выполни `VACUUM`, вставь удалённое обратно, снова удали и сделай `VACUUM FULL`. Сравни размеры. Затем `TRUNCATE`: откатывается ли он и что с файлом?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_t WITH (autovacuum_enabled = false) AS SELECT * FROM order_items WHERE id <= 500000;
ALTER TABLE tmp_t ADD PRIMARY KEY (id);
SELECT pg_size_pretty(pg_relation_size('tmp_t')), count(*) FROM tmp_t;     -- 25 MB, 500000

DELETE FROM tmp_t WHERE id % 2 = 0;                                         -- DELETE 250000
SELECT pg_size_pretty(pg_relation_size('tmp_t')), count(*) FROM tmp_t;     -- 25 MB, 250000
VACUUM tmp_t;
SELECT pg_size_pretty(pg_relation_size('tmp_t'));                           -- 25 MB

INSERT INTO tmp_t SELECT * FROM order_items WHERE id <= 500000 AND id % 2 = 0;
SELECT pg_size_pretty(pg_relation_size('tmp_t')), count(*) FROM tmp_t;     -- 25 MB, 500000

DELETE FROM tmp_t WHERE id % 2 = 0;
VACUUM FULL tmp_t;
SELECT pg_size_pretty(pg_relation_size('tmp_t'));                           -- 12 MB

BEGIN; TRUNCATE tmp_t; SELECT count(*) FROM tmp_t; ROLLBACK;                -- 0
SELECT count(*) FROM tmp_t;                                                 -- 250000
TRUNCATE tmp_t;
SELECT pg_size_pretty(pg_relation_size('tmp_t')), count(*) FROM tmp_t;     -- 0 bytes, 0
DROP TABLE tmp_t;
```
Проверь себя: 25 МБ после `DELETE` и после `VACUUM` (место остаётся внутри таблицы), снова 25 МБ после повторной вставки (переиспользовано), 12 МБ после `VACUUM FULL`, `TRUNCATE` откатывается (после `ROLLBACK` снова 250000 строк), а настоящий `TRUNCATE` даёт 0 байт. `DELETE` помечает строки мёртвыми и не уменьшает файл; `VACUUM` отдаёт ОС только пустой «хвост» файла. `TRUNCATE` не сканирует строки, а заменяет файл новым пустым: мгновенно, но берёт `ACCESS EXCLUSIVE` и не запускает построчные триггеры `DELETE`. Для «выбросить таблицу целиком» это правильный инструмент, для выборочной очистки нет.
</details>

### 9. CLUSTER и физический порядок
Скопируй 300000 заказов в `tmp_c` с индексом по `customer_id`. Выбери клиентов с `id` от 100 до 130, посмотри корреляцию столбца и план. Выполни `CLUSTER` по индексу, повтори. Что произойдёт с корреляцией после новых вставок?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_c WITH (autovacuum_enabled = false) AS SELECT * FROM orders WHERE id <= 300000;
CREATE INDEX tmp_c_cust ON tmp_c (customer_id);
ANALYZE tmp_c;
SELECT round(correlation::numeric, 3) FROM pg_stats
WHERE tablename = 'tmp_c' AND attname = 'customer_id';                      -- 0.011
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF, TIMING OFF, SUMMARY OFF)
SELECT * FROM tmp_c WHERE customer_id BETWEEN 100 AND 130;
-- Bitmap Heap Scan, Heap Blocks: exact=1436, Buffers: shared hit=1438 read=2

CLUSTER tmp_c USING tmp_c_cust;
ANALYZE tmp_c;
SELECT round(correlation::numeric, 3) FROM pg_stats
WHERE tablename = 'tmp_c' AND attname = 'customer_id';                      -- 1.000
EXPLAIN (ANALYZE, BUFFERS, COSTS OFF, TIMING OFF, SUMMARY OFF)
SELECT * FROM tmp_c WHERE customer_id BETWEEN 100 AND 130;
-- Index Scan using tmp_c_cust, Buffers: shared hit=21 read=2

INSERT INTO tmp_c
SELECT id + 1000000, customer_id, status, created_at, shipped_at, total_amount FROM orders WHERE id <= 5000;
ANALYZE tmp_c;
SELECT round(correlation::numeric, 3) FROM pg_stats
WHERE tablename = 'tmp_c' AND attname = 'customer_id';                      -- 0.966
DROP TABLE tmp_c;
```
Проверь себя: корреляция 0.011 → 1.000 → 0.966; те же 2089 строк до `CLUSTER` читаются через `Bitmap Heap Scan` по 1436 блокам (1440 обращений к буферам), после — `Index Scan` по 23 обращениям. `CLUSTER` физически переписывает таблицу в порядке индекса, поэтому нужные строки лежат рядом и соседние страницы читаются подряд; корреляция из `pg_stats` показывает, насколько порядок на диске совпадает с порядком столбца (1 — идеально, около 0 — случайно). Порядок не поддерживается: новые строки идут в конец, и со временем корреляция падает, `CLUSTER` нужно повторять. Он берёт `ACCESS EXCLUSIVE` на всё время работы, как `VACUUM FULL`.
</details>
