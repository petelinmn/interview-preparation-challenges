# Планы, индексы и статистика

Сначала попробуй сам, потом открывай спойлер. Все запросы и планы ниже сняты запуском на PostgreSQL 17 (`postgres:17-alpine`) на базе, созданной `init.sql`.

**Как сравнивать со своим результатом**

- Время зависит от машины и кэша: важно соотношение «до/после» и форма плана, а не миллисекунды.
- Конкретные числа (429 заказов у клиента 42, 3515 строк в задании 6) верны для данных из `init.sql` с `setseed(0.42)`. Если пересоздашь базу после правки скрипта, они могут отличаться.
- Планы ниже сокращены до значимых строк. Снимай их так: `EXPLAIN (ANALYZE, BUFFERS)`.
- После каждого опыта возвращай базу к исходному виду: `DROP INDEX ...`.

---

## Задание 1. EXPLAIN и сортировка

Запрос:

```sql
EXPLAIN (ANALYZE, BUFFERS)
SELECT id, total_amount FROM orders
WHERE customer_id = 42 ORDER BY created_at DESC LIMIT 10;
```

<details>
<summary>Ответ</summary>

**Без индекса** (59 мс): `Parallel Seq Scan on orders` читает все 1 000 000 строк (`Rows Removed by Filter: 333190` на каждого из 3 процессов, `Buffers: read=13630`), затем `Sort` с методом top-N heapsort и `Gather Merge`.

**Нужный индекс**: равенство по `customer_id` и сортировка по `created_at`, значит составной индекс с равенством первым:

```sql
CREATE INDEX idx_orders_customer_created ON orders (customer_id, created_at DESC);
```

План после (0,1 мс, в ~500 раз быстрее):

```text
Limit (actual time=0.037..0.082 rows=10)
  ->  Index Scan using idx_orders_customer_created on orders
        Index Cond: (customer_id = 42)
        Buffers: shared hit=2 read=11
```

Узла `Sort` нет: индекс уже отдаёт строки в нужном порядке, а `Limit` останавливается после 10 строк. Читается 13 страниц вместо 17 тысяч.

**Что даёт индекс только по `(customer_id)`** (2,9 мс): `Bitmap Index Scan` + `Bitmap Heap Scan` читает все 429 заказов клиента (`Heap Blocks: exact=423`), затем `Sort` сортирует их. Фильтр ускорен, сортировка осталась.

Как читать план: от самого вложенного узла наружу. Сравнивай `rows=` и `actual rows=`, смотри `Buffers` и `Rows Removed by Filter`.

Очистка: `DROP INDEX idx_orders_customer_created;`
</details>

---

## Задание 2. JOIN и индекс на внешнем ключе

Запрос:

```sql
EXPLAIN (ANALYZE)
SELECT o.id, o.created_at, p.name, i.quantity, i.unit_price
FROM orders o
JOIN order_items i ON i.order_id = o.id
JOIN products p    ON p.id = i.product_id
WHERE o.customer_id = 42;
```

<details>
<summary>Ответ</summary>

**Без индексов** (263 мс): `Parallel Hash Join` между `orders` (после фильтра около 430 строк) и `order_items`, у которой `Parallel Seq Scan` читает все ~3 млн строк (`rows=1000133 loops=3`). К `products` присоединение идёт через `Nested Loop` и `Index Scan using products_pkey`: первичный ключ индексирован.

**Какие индексы нужны**: PostgreSQL не создаёт индексы на внешних ключах сам. Нужны оба:

```sql
CREATE INDEX idx_orders_customer ON orders (customer_id);
CREATE INDEX idx_items_order     ON order_items (order_id);
```

**После** (9 мс, в ~28 раз быстрее):

```text
Nested Loop
  ->  Nested Loop
        ->  Bitmap Heap Scan on orders o   (rows=429)
              ->  Bitmap Index Scan on idx_orders_customer
        ->  Index Scan using idx_items_order on order_items i  (rows=3 loops=429)
  ->  Index Scan using products_pkey on products p              (loops=1276)
```

Выбор алгоритма определяют оценки числа строк. Заказов у клиента мало, поэтому для каждого дешевле поискать позиции по индексу (Nested Loop). Если выбрать клиента с десятками тысяч строк или читать почти всю таблицу, планировщик перейдёт на Hash Join. Попробуй `WHERE o.created_at >= '2025-12-01'` и сравни.

Очистка: `DROP INDEX idx_orders_customer, idx_items_order;`
</details>

---

## Задание 3. Антиджойн: заказы без платежа

<details>
<summary>Ответ</summary>

Во всех трёх вариантах результат один: **142 589** заказов (125 тыс. заказов в статусе `new` и ~2% остальных).

```sql
-- 1. NOT EXISTS
SELECT count(*) FROM orders o
WHERE NOT EXISTS (SELECT 1 FROM payments p WHERE p.order_id = o.id);

-- 2. LEFT JOIN ... IS NULL
SELECT count(*) FROM orders o
LEFT JOIN payments p ON p.order_id = o.id
WHERE p.id IS NULL;

-- 3. NOT IN
SELECT count(*) FROM orders o
WHERE o.id NOT IN (SELECT order_id FROM payments);
```

| Вариант | План | Время |
|---|---|---|
| `NOT EXISTS` | `Parallel Hash Anti Join` | 301 мс |
| `LEFT JOIN ... IS NULL` | `Parallel Hash Right Join` с фильтром `p.id IS NULL` (`Rows Removed by Filter: 285804`) | 311 мс |
| `NOT IN` | `Parallel Seq Scan` с фильтром `NOT (ANY (id = (SubPlan 1)))`, подзапрос не хешируется | **не завершился за 5 минут**, отменён |

Выводы:

- `NOT EXISTS` и `LEFT JOIN` планировщик приводит к одному и тому же алгоритму. `NOT EXISTS` читается лучше и сразу выражает намерение, `LEFT JOIN` приходится сопровождать `IS NULL`.
- `NOT IN` здесь катастрофа. Хеш подзапроса (857 тысяч значений) не помещается в `work_mem` (по умолчанию 4 МБ), поэтому подзапрос выполняется как `Materialize` и просматривается заново для каждой строки `orders`. С `SET work_mem = '128MB'` план превращается в `hashed SubPlan` и запрос выполняется за 519 мс, но полагаться на это не стоит.
- `NOT IN` ещё и семантически опасен: если в подзапросе встретится хотя бы один `NULL`, результат окажется пустым. Проверка: `SELECT 1 WHERE 1 NOT IN (SELECT x FROM (VALUES (2),(NULL::int)) v(x));` вернёт 0 строк, хотя 1 не равна ни 2, ни NULL по смыслу. Здесь `payments.order_id` объявлен `NOT NULL`, поэтому проблемы нет, но запрос хрупок.
- Индекс `payments(order_id)` для этого запроса почти не помогает (251 мс вместо 301): нужно проверить все заказы, значит быстрее прочитать обе таблицы целиком. Индекс выиграл бы для антиджойна по небольшой выборке заказов.

Рекомендация: пиши `NOT EXISTS`.
</details>

---

## Задание 4. Оконные функции

<details>
<summary>Ответ: топ-3 товара по выручке в каждой категории</summary>

```sql
WITH rev AS (
  SELECT p.category_id, p.id AS product_id, sum(i.quantity * i.unit_price) AS revenue
  FROM order_items i JOIN products p ON p.id = i.product_id
  GROUP BY p.category_id, p.id
), ranked AS (
  SELECT *,
         row_number() OVER (PARTITION BY category_id ORDER BY revenue DESC) AS rn,
         rank()       OVER (PARTITION BY category_id ORDER BY revenue DESC) AS rk
  FROM rev
)
SELECT category_id, product_id, round(revenue, 2) AS revenue, rn, rk
FROM ranked WHERE rn <= 3
ORDER BY category_id, rn;
```

Начало результата (категории 201 и 202):

```text
 category_id | product_id |  revenue   | rn | rk
-------------+------------+------------+----+----
         201 |        240 | 2345223.54 |  1 |  1
         201 |        627 | 1395965.60 |  2 |  2
         201 |        471 | 1214285.12 |  3 |  3
         202 |         66 | 2558618.28 |  1 |  1
         ...
```

Разница функций проявляется при равной выручке: `row_number()` всё равно нумерует 1, 2, 3 (порядок среди равных произвольный), `rank()` даёт одинаковый номер и пропускает следующий (1, 1, 3), `dense_rank()` не пропускает (1, 1, 2). В данных `shop` выручка по товарам не повторяется, поэтому `rn` и `rk` совпадают: добавь искусственные дубли, чтобы увидеть разницу. Фильтровать по оконной функции в `WHERE` того же запроса нельзя: окно считается после `WHERE`, поэтому нужен подзапрос или CTE.
</details>

<details>
<summary>Ответ: нарастающая сумма и разница с предыдущим заказом</summary>

```sql
SELECT id, created_at::date AS d, total_amount,
       sum(total_amount) OVER (ORDER BY created_at, id)  AS running,
       created_at - lag(created_at) OVER (ORDER BY created_at, id) AS gap
FROM orders
WHERE customer_id = 42
ORDER BY created_at, id;
```

```text
   id   |     d      | total_amount | running |          gap
--------+------------+--------------+---------+------------------------
 543040 | 2023-01-03 |      1100.63 | 1100.63 |
 334146 | 2023-01-07 |        15.00 | 1115.63 | 3 days 14:23:38.890452
 339511 | 2023-01-07 |       715.52 | 1831.15 | 08:21:08.185119
 945564 | 2023-01-08 |      2055.79 | 3886.94 | 1 day 03:53:02.199188
```

- Окно `OVER (ORDER BY ...)` без указания рамки по умолчанию равно `RANGE BETWEEN UNBOUNDED PRECEDING AND CURRENT ROW`: сумма растёт от начала до текущей строки. Добавь `id` в `ORDER BY`, иначе строки с одинаковым `created_at` получат одну и ту же сумму (рамка `RANGE` включает «равных»).
- У первой строки `lag` возвращает `NULL`, и разница тоже `NULL`. Значение по умолчанию задаётся третьим аргументом: `lag(x, 1, значение)`.
- Чтобы считать отдельно по каждому клиенту без `WHERE`, добавь `PARTITION BY customer_id`.
</details>

<details>
<summary>Ответ: скользящее среднее за 7 дней</summary>

```sql
WITH daily AS (
  SELECT created_at::date AS d, sum(total_amount) AS s
  FROM orders GROUP BY 1
)
SELECT d, s,
       avg(s) OVER (ORDER BY d ROWS  BETWEEN 6 PRECEDING AND CURRENT ROW) AS avg7_rows,
       avg(s) OVER (ORDER BY d RANGE BETWEEN INTERVAL '6 days' PRECEDING AND CURRENT ROW) AS avg7_range
FROM daily ORDER BY d;
```

```text
     d      |     s      | avg7_rows  | avg7_range
------------+------------+------------+------------
 2025-12-01 | 1786066.37 | 1786066.37 | 1786066.37
 2025-12-02 | 1690315.48 | 1738190.93 | 1738190.93
 2025-12-03 | 1803838.97 | 1760073.61 | 1760073.61
```

В первых строках окно короче 7 дней, поэтому среднее считается по доступным. `ROWS` берёт 7 **строк**, `RANGE ... INTERVAL` берёт строки за 7 **календарных дней**. Пока в данных нет пропущенных дней, результаты совпадают. Если за день заказов нет, `ROWS` захватит более ранние даты, а `RANGE` останется в пределах недели. Здесь заказы есть каждый день, поэтому разница не видна: удали один день из выборки и сравни.
</details>

---

## Задание 5. Рекурсивные CTE

<details>
<summary>Ответ: все подкатегории категории 1</summary>

```sql
WITH RECURSIVE t AS (
  SELECT id, parent_id, name, 0 AS depth FROM categories WHERE id = 1
  UNION ALL
  SELECT c.id, c.parent_id, c.name, t.depth + 1
  FROM categories c JOIN t ON c.parent_id = t.id
)
SELECT * FROM t ORDER BY depth, id;
```

Результат в сжатом виде: на глубине 0 одна категория (1), на глубине 1 четыре (101–104), на глубине 2 восемь (201–208): всего 13 строк. Первая часть до `UNION ALL` задаёт начальную строку, вторая повторяется, пока даёт новые строки.
</details>

<details>
<summary>Ответ: цепочка руководителей сотрудника</summary>

Идём вверх: соединение направлено на `manager_id`.

```sql
WITH RECURSIVE chain AS (
  SELECT id, manager_id, full_name, 0 AS lvl FROM employees WHERE id = 300
  UNION ALL
  SELECT e.id, e.manager_id, e.full_name, chain.lvl + 1
  FROM employees e JOIN chain ON e.id = chain.manager_id
)
SELECT * FROM chain ORDER BY lvl;
```

```text
 id  | manager_id |  full_name   | lvl
-----+------------+--------------+-----
 300 |        278 | Employee 300 |   0
 278 |         97 | Employee 278 |   1
  97 |         12 | Employee 97  |   2
  12 |          1 | Employee 12  |   3
   1 |            | Employee 1   |   4
```

Рекурсия закончилась сама: у сотрудника 1 `manager_id` равен `NULL`, и соединение больше ничего не находит. Если в данных есть цикл, рекурсия бесконечна: защищайся предложением `CYCLE id SET is_cycle USING path` (PostgreSQL 14+) или счётчиком глубины в `WHERE`.
</details>

<details>
<summary>Ответ: глубина цепочки referred_by</summary>

Для конкретного клиента (у клиента 99999 рефереров нет, поэтому глубина 0; клиент 99164 имеет цепочку из 3 рефереров):

```sql
WITH RECURSIVE r AS (
  SELECT id, referred_by, 0 AS depth FROM customers WHERE id = 99164
  UNION ALL
  SELECT c.id, c.referred_by, r.depth + 1
  FROM customers c JOIN r ON c.id = r.referred_by
)
SELECT max(depth) AS depth FROM r;   -- 3
```

Максимальная глубина по всей базе: идём вниз от корней (клиентов без реферера, у которых есть приглашённые).

```sql
WITH RECURSIVE r AS (
  SELECT id, 0 AS depth FROM customers
  WHERE referred_by IS NULL
    AND id IN (SELECT referred_by FROM customers WHERE referred_by IS NOT NULL)
  UNION ALL
  SELECT c.id, r.depth + 1 FROM customers c JOIN r ON c.referred_by = r.id
)
SELECT max(depth) FROM r;   -- 7
```

Проверка здравого смысла: `referred_by` всегда указывает на клиента с меньшим `id`, поэтому циклов быть не может.
</details>

---

## Задание 6. Составные, частичные и покрывающие индексы

<details>
<summary>Ответ: порядок колонок</summary>

Запрос: `SELECT id FROM orders WHERE status = 'paid' AND created_at >= '2025-12-01'` (3515 строк).

| Индекс | План | Время | Страницы индекса |
|---|---|---|---|
| нет | `Parallel Seq Scan` | 49 мс | — |
| `(created_at, status)` | `Bitmap Index Scan` | 17,9 мс | 127 |
| `(status, created_at)` | `Bitmap Index Scan` | 3,6 мс | 17 |

Правило: колонки с условием на **равенство** идут первыми, колонка с **диапазоном** последней. Индекс `(status, created_at)` позволяет спуститься на `status = 'paid'` и прочитать непрерывный отрезок дат. Индекс `(created_at, status)` вынужден прочитать все записи с датой от 1 декабря всех статусов и отфильтровать нужный статус внутри индекса (127 страниц вместо 17). Размер индекса `(status, created_at)` равен 36 МБ.

Очистка: `DROP INDEX` для созданных индексов.
</details>

<details>
<summary>Ответ: частичный индекс</summary>

Запрос: `WHERE status = 'new' AND created_at < '2023-02-01'` (3499 строк).

```sql
CREATE INDEX i_new_partial ON orders (created_at) WHERE status = 'new';
```

- Без индекса: `Parallel Seq Scan`, 37,5 мс.
- С частичным индексом: `Bitmap Index Scan` (условие `status = 'new'` не попало в `Index Cond`, оно заложено в сам индекс), 13 мс.
- Размер: **2768 КБ** против **21 МБ** у полного индекса `(created_at)`. Частичный индекс в 8 раз меньше, потому что содержит только 12,5% строк, и реже обновляется.
- Условие запроса должно **логически следовать** из условия индекса. Тот же запрос со `status = 'paid'` частичный индекс не использует: остаётся `Seq Scan`.

Подходит для «горячего» подмножества: необработанные заказы, неудалённые записи, `WHERE active`.
</details>

<details>
<summary>Ответ: покрывающий индекс и Index Only Scan</summary>

Запрос: `SELECT total_amount FROM orders WHERE customer_id = 42`.

```sql
CREATE INDEX i_cust_cov ON orders (customer_id) INCLUDE (total_amount);
```

| Индекс | План | Время |
|---|---|---|
| `(customer_id)` | `Bitmap Heap Scan`, 423 страницы таблицы | 0,87 мс |
| `(customer_id) INCLUDE (total_amount)` | `Index Only Scan`, `Heap Fetches: 0` | 0,13 мс |

`INCLUDE` кладёт колонку в листья индекса, но не использует её для поиска и сортировки. Таблицу читать не нужно, если страницы помечены в карте видимости (`Heap Fetches: 0`). Карту видимости обновляет `VACUUM`: после массовых изменений без него `Heap Fetches` вырастет, и выигрыш уменьшится. Платишь размером индекса и скоростью записи.
</details>

---

## Задание 7. jsonb: GIN или индекс по выражению

<details>
<summary>Ответ</summary>

Таблица `products` маленькая (10 000 строк, 1,4 МБ), поэтому все запросы быстрые, но разницу видно.

| Запрос | Без индекса | Индекс | С индексом |
|---|---|---|---|
| `attrs->>'color' = 'red'` (2033 строки) | `Seq Scan`, 5,1 мс | по выражению `((attrs->>'color'))` | `Bitmap Index Scan`, 0,58 мс |
| `attrs @> '{"color":"red","tags":"eco"}'` (419 строк) | `Seq Scan`, 4,1 мс | GIN по `attrs` | `Bitmap Index Scan`, 1,18 мс |
| `attrs @> '{"color":"red"}'` | — | GIN по `attrs` | `Bitmap Index Scan`, 1,29 мс |

```sql
CREATE INDEX i_expr ON products ((attrs->>'color'));
CREATE INDEX i_gin  ON products USING gin (attrs);
```

Размеры: GIN **408 КБ**, индекс по выражению **88 КБ**.

Что запомнить:

- Индекс по выражению работает только для запроса с **тем же выражением**: `attrs->>'color' = ...`. Запрос `attrs @> '{"color":"red"}'` его не использует, а GIN не помогает запросу с `->>`: в моём прогоне `->>` по GIN не шёл, а использовал только индекс по выражению.
- GIN поддерживает операторы `@>`, `?`, `?|`, `?&`, `@?`, `@@` и сразу покрывает любые ключи документа. Он больше и медленнее на запись.
- Индекс по выражению маленький и быстрый, когда ты запрашиваешь один известный ключ.
- В последнем запросе (`color = 'red'` и `weight_g < 60`) использован только индекс по цвету, а вес проверяется фильтром (`Rows Removed by Filter: 2029`). Для такого запроса понадобится составной индекс по выражениям.

Очистка: `DROP INDEX i_expr, i_gin;`
</details>

---

## Задание 8. Статистика планировщика

<details>
<summary>Ответ: расширенная статистика (CREATE STATISTICS)</summary>

Статусы и `shipped_at` связаны: у `new` отправки не бывает. Обычная статистика считает колонки независимыми и перемножает вероятности.

```sql
SET max_parallel_workers_per_gather = 0;   -- чтобы rows= был итоговым
EXPLAIN SELECT * FROM orders WHERE status = 'new' AND shipped_at IS NULL;
-- rows=47509   (на самом деле 125109)

CREATE STATISTICS s_orders_ship (mcv) ON status, shipped_at FROM orders;
ANALYZE orders;
EXPLAIN SELECT * FROM orders WHERE status = 'new' AND shipped_at IS NULL;
-- rows=125967
```

До: оценка 47 509 при факте 125 109, ошибка в 2,6 раза. После: 125 967, почти точно. Список частых комбинаций (`mcv`) хранит пары (`new`, `NULL`) с реальной долей. Ошибка в `rows=` влияет на выбор алгоритма соединения, порядок JOIN и использование индекса: чем больше соединений, тем сильнее копится.

Ограничения: расширенная статистика помогает только для комбинаций, которые попали в список частых. Запрос `status = 'delivered' AND shipped_at IS NULL` (фактически 0 строк) по-прежнему оценивается примерно в 187 тысяч строк. Также статистика по выражению `(shipped_at IS NULL)` в моём опыте не применилась к условию `shipped_at IS NULL`, поэтому указывай колонки.

Очистка: `DROP STATISTICS s_orders_ship; ANALYZE orders;`
</details>

<details>
<summary>Ответ: default_statistics_target</summary>

```sql
EXPLAIN SELECT * FROM orders WHERE customer_id = 42;
-- rows=467 (всего), фактически 429

ALTER TABLE orders ALTER COLUMN customer_id SET STATISTICS 1000;
ANALYZE orders;
EXPLAIN SELECT * FROM orders WHERE customer_id = 42;
-- rows=440
```

По умолчанию `default_statistics_target = 100`: `ANALYZE` берёт выборку ~30 000 строк и хранит до 100 самых частых значений и 100 границ гистограммы. С целью 1000 выборка и списки больше, оценка ближе к факту (440 против 467 при 429).
Цена: `ANALYZE` дольше, `pg_statistic` больше, планирование чуть дороже. Повышай для колонок с перекошенным распределением, где оценка сильно ошибается, а не для всех.

Числа немного меняются от запуска к запуску: `ANALYZE` использует случайную выборку.

Вернуть как было: `ALTER TABLE orders ALTER COLUMN customer_id SET STATISTICS -1; ANALYZE orders;`
</details>
