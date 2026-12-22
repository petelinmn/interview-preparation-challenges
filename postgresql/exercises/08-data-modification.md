# Изменение данных

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

**Правила безопасности.** Эти задачи меняют данные: выполняй их в одном сеансе `psql`, внутри `BEGIN ... ROLLBACK` или на временных таблицах (`CREATE TEMP TABLE`). Они исчезают вместе с сеансом, и `shop` остаётся прежним.

### 1. UPDATE ... FROM и проверка
Сломай сумму заказов с `id` до 1000 (`total_amount = 0`), найди расхождения с суммой позиций (`sum(quantity * unit_price)`), исправь их одним `UPDATE ... FROM` и убедись, что расхождений не осталось. Всё внутри транзакции с откатом.

<details><summary>Решение</summary>

```sql
BEGIN;

UPDATE orders SET total_amount = 0 WHERE id <= 1000;                              -- UPDATE 1000

SELECT count(*) AS broken FROM orders o
JOIN (SELECT order_id, sum(quantity * unit_price) s FROM order_items
      WHERE order_id <= 1000 GROUP BY 1) i ON i.order_id = o.id
WHERE o.total_amount <> i.s;                                                       -- 1000

UPDATE orders o SET total_amount = i.s
FROM (SELECT order_id, sum(quantity * unit_price) AS s FROM order_items
      WHERE order_id <= 1000 GROUP BY order_id) i
WHERE i.order_id = o.id AND o.total_amount IS DISTINCT FROM i.s;                   -- UPDATE 1000

-- повтор запроса «broken» даёт 0

ROLLBACK;
SELECT count(*) FROM orders WHERE id <= 1000 AND total_amount = 0;                 -- 0
```
Проверь себя: `UPDATE 1000`, `broken = 1000`, второй `UPDATE 1000`, после него расхождений 0, после `ROLLBACK` нулевых сумм в таблице 0. `IS DISTINCT FROM` сравнивает с учётом `NULL` и не трогает строки, которые уже верны.
</details>

### 2. Upsert: INSERT ... ON CONFLICT
Создай временную таблицу `daily_revenue(day date PRIMARY KEY, orders int, revenue numeric)`. Загрузи в неё статистику заказов с 1 по 10 января 2023 года, затем выполни тот же запрос для 6–15 января так, чтобы существующие дни обновились. Как отличить вставленные строки от обновлённых? Что даёт `DO NOTHING`?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE daily_revenue (day date PRIMARY KEY, orders int NOT NULL, revenue numeric(14,2) NOT NULL);

-- первая загрузка: 1–10 января
INSERT INTO daily_revenue
SELECT created_at::date, count(*), sum(total_amount)
FROM orders WHERE created_at >= '2023-01-01' AND created_at < '2023-01-11' GROUP BY 1;

-- вторая: 6–15 января, существующие дни обновляются
INSERT INTO daily_revenue
SELECT created_at::date, count(*), sum(total_amount)
FROM orders WHERE created_at >= '2023-01-06' AND created_at < '2023-01-16' GROUP BY 1
ON CONFLICT (day) DO UPDATE SET orders = EXCLUDED.orders, revenue = EXCLUDED.revenue
RETURNING day, (xmax = 0) AS inserted;

INSERT INTO daily_revenue VALUES ('2023-01-01', 0, 0) ON CONFLICT (day) DO NOTHING RETURNING *;
```
Проверь себя: первая загрузка (1–10 января) — 10 вставок. Вторая (6–15 января): в `RETURNING` для дней 6–10 `inserted = f`, для 11–15 `t`; в таблице 15 строк (с 1 по 15 января). Запрос с `DO NOTHING` возвращает 0 строк и существующую строку не меняет (за 1 января лежит 871 заказ и 1623341.73). `EXCLUDED` — строка, которую пытались вставить. Проверка `xmax = 0` опирается на внутреннее устройство и не гарантирована документацией: для надёжного учёта используй отдельный механизм.
</details>

### 3. Перенос строк одним запросом (DELETE ... RETURNING в CTE)
Скопируй заказы клиентов с `id <= 100` во временную таблицу `orders_copy`, создай пустую `orders_archive` такой же структуры и перенеси в архив все отменённые заказы одним оператором. Сверь количества до и после.

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE orders_copy AS SELECT * FROM orders WHERE customer_id <= 100;
CREATE TEMP TABLE orders_archive (LIKE orders_copy);

WITH moved AS (DELETE FROM orders_copy WHERE status = 'cancelled' RETURNING *)
INSERT INTO orders_archive SELECT * FROM moved;

SELECT (SELECT count(*) FROM orders_copy) AS left_in_copy,
       (SELECT count(*) FROM orders_archive) AS in_archive;
```
Проверь себя: в копии 63341 заказ, из них отменённых 7860; после переноса `left_in_copy = 55481`, `in_archive = 7860`. Оператор атомарен: строки не потеряются и не задвоятся, даже если запрос прервётся. Это основа архивации и очередей.
</details>

### 4. MERGE
Во временной копии `products_copy` пять первых товаров. Есть «прайс-лист» из строк: `(1, 1.00)`, `(2, текущая цена товара 2)`, `(3, 777.00)`, `(6, новый товар, 10.00)`. Синхронизируй копию одним `MERGE`: цены изменить, только если они отличаются, неизвестный товар добавить; выведи, что произошло с каждой строкой.

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE products_copy AS
  SELECT id, category_id, sku, name, price, active FROM products WHERE id <= 5;
ALTER TABLE products_copy ADD PRIMARY KEY (id);

CREATE TEMP TABLE price_feed (id int, name text, price numeric(10,2));
INSERT INTO price_feed VALUES
  (1, 'x', 1.00),
  (2, 'x', (SELECT price FROM products WHERE id = 2)),
  (3, 'x', 777.00),
  (6, 'New product', 10.00);

MERGE INTO products_copy t
USING price_feed s ON s.id = t.id
WHEN MATCHED AND t.price IS DISTINCT FROM s.price THEN UPDATE SET price = s.price
WHEN NOT MATCHED THEN
  INSERT (id, category_id, sku, name, price, active) VALUES (s.id, 201, 'SKU-NEW', s.name, s.price, true)
RETURNING merge_action(), t.id, t.price;
```
Проверь себя: `MERGE 3`: `UPDATE` для товара 1 (цена 1.00) и 3 (777.00), `INSERT` для товара 6 (10.00); товар 2 не тронут, потому что цена совпала. `merge_action()` и `RETURNING` в `MERGE` появились в PostgreSQL 17 (сам `MERGE` — в 15). Одновременные вставки одного ключа из разных сеансов `MERGE` не защищает: для этого нужен `ON CONFLICT`.
</details>

### 5. Удаление дубликатов
Во временной таблице `dup(id, customer_id, product_id)` девять строк и ещё четыре повторяющие пары `(customer_id, product_id)` с другими `id`. Оставь по одной строке для каждой пары (с наименьшим `id`). Реши двумя способами: `DELETE ... USING` и оконной функцией.

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE dup AS
  SELECT id, 7 AS customer_id, (id % 3) AS product_id FROM generate_series(1, 9) id;
INSERT INTO dup SELECT id + 100, 7, id % 3 FROM generate_series(1, 4) id;     -- 13 строк, 3 разные пары

-- способ 1: самосоединение
DELETE FROM dup d USING dup k
WHERE d.customer_id = k.customer_id AND d.product_id = k.product_id AND d.id > k.id;   -- DELETE 10

-- способ 2 (на свежей копии таблицы): окно
DELETE FROM dup WHERE id IN (
  SELECT id FROM (SELECT id, row_number() OVER (PARTITION BY customer_id, product_id ORDER BY id) rn FROM dup) t
  WHERE rn > 1);
```
Проверь себя: до очистки 13 строк и 3 различные пары; оба способа удаляют 10 строк и оставляют `id` 1, 2, 3. Перед массовым `DELETE` посмотри, что он заденет: замени его на `SELECT` с тем же `WHERE`, и всегда пробуй в транзакции.
</details>
