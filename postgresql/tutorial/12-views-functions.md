# Урок 12. Представления, функции и триггеры

Время: ~45 минут. Схема и запуск: [README](../README.md). Подробнее: [12-views-functions-triggers.md](../exercises/12-views-functions-triggers.md).

Объекты создаются внутри транзакции и откатываются: в базе ничего не остаётся.

## C# → SQL

| .NET | PostgreSQL |
|---|---|
| готовый запрос в репозитории / `IQueryable` | `CREATE VIEW name AS SELECT ...` |
| кэш результата запроса | `CREATE MATERIALIZED VIEW` + `REFRESH MATERIALIZED VIEW` |
| статический метод `Total(order)` | `CREATE FUNCTION total(...) RETURNS numeric` |
| метод, возвращающий `IEnumerable<T>` | `RETURNS TABLE (...)` / `RETURNS SETOF` |
| хранимая процедура | `CREATE PROCEDURE ... ; CALL proc(...)` |
| `throw new Exception` / `try-catch` | `RAISE EXCEPTION`, блок `EXCEPTION WHEN ... THEN` |
| `SaveChanges` перехватчик / `DbContext.SavingChanges` | триггер `BEFORE/AFTER INSERT OR UPDATE ON t FOR EACH ROW` |
| аудит `CreatedAt/UpdatedAt` | триггер или `DEFAULT now()` |

## Главное

**Представление (VIEW)** — сохранённый запрос с именем: читается как таблица, всегда актуально, **данных не хранит**. Скрывает сложные соединения, ограничивает набор колонок (права доступа). Простые представления допускают `INSERT/UPDATE`. Планировщик «раскрывает» представление в запрос, поэтому индексы базовых таблиц работают.

**Материализованное представление** хранит результат запроса на диске; быстрое чтение, но данные **устаревают** до `REFRESH MATERIALIZED VIEW` (с `CONCURRENTLY` — без блокировки читателей, нужен уникальный индекс). Подходит для тяжёлых отчётов с допустимой задержкой.

**Функции.** `LANGUAGE sql` — тело из одного запроса (планировщик может «вставить» его в запрос, быстро); `LANGUAGE plpgsql` — с переменными, ветвлением, циклами, исключениями. Метки изменчивости: `IMMUTABLE` (результат зависит только от аргументов), `STABLE` (не меняет данные, в рамках запроса постоянна), `VOLATILE` (по умолчанию). Для индексов по выражению функция обязана быть `IMMUTABLE`. **Процедуры** (`CALL`) могут управлять транзакциями.

**Триггер** — функция, автоматически вызываемая на изменение строки или оператора: `BEFORE` (можно изменить `NEW` или отменить) и `AFTER`; в функции доступны `NEW`, `OLD`, `TG_OP`. Подходит для аудита и инвариантов, которые нельзя выразить `CHECK`. **Осторожно:** триггеры выполняются неявно, усложняют отладку и замедляют массовые операции; бизнес-логику лучше держать в одном месте.

**Бизнес-логика в базе или в приложении?** Инварианты данных (целостность, аудит) — в базе (ограничения, триггеры); сценарии и правила, которые часто меняются — в приложении. Тестируемость и версионирование в приложении обычно лучше.

## Примеры

Представление и материализованное представление:

```sql
BEGIN;
CREATE VIEW v_customer_revenue AS
SELECT c.id AS customer_id, c.country_code, count(o.id) AS orders, COALESCE(sum(o.total_amount), 0) AS revenue
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id AND o.status IN ('paid', 'shipped', 'delivered')
GROUP BY c.id, c.country_code;

SELECT * FROM v_customer_revenue WHERE customer_id BETWEEN 99990 AND 99993 ORDER BY customer_id;

CREATE MATERIALIZED VIEW mv_country_revenue AS
SELECT country_code, sum(revenue) AS revenue FROM v_customer_revenue GROUP BY country_code;
SELECT * FROM mv_country_revenue ORDER BY revenue DESC LIMIT 3;
ROLLBACK;
```

Результат:

```text
 customer_id | country_code | orders | revenue
-------------+--------------+--------+----------
       99990 | CA           |      1 |  1634.82
       99991 | SE           |      0 |        0
       99992 | ES           |      1 |  2136.48
       99993 | PL           |      7 | 13004.89
(4 rows)

SELECT 12
 country_code |   revenue
--------------+--------------
 US           | 412079220.06
 DE           | 162560636.43
 FR           | 127758931.75
(3 rows)
```

Функции — на `sql` и на `plpgsql` с исключением:

```sql
BEGIN;
CREATE FUNCTION vat(price numeric, rate numeric DEFAULT 0.2) RETURNS numeric
LANGUAGE sql IMMUTABLE AS $$ SELECT round(price * rate, 2) $$;

CREATE FUNCTION safe_div(a numeric, b numeric) RETURNS numeric LANGUAGE plpgsql AS $$
BEGIN
    IF b = 0 THEN
        RAISE EXCEPTION 'division by zero for %', a USING ERRCODE = 'division_by_zero';
    END IF;
    RETURN a / b;
END $$;

SELECT vat(100), vat(100, 0.1), safe_div(10, 4);
SELECT safe_div(1, 0);
ROLLBACK;
```

Результат:

```text
  vat  |  vat  |      safe_div
-------+-------+--------------------
 20.00 | 10.00 | 2.5000000000000000
(1 row)

ERROR:  division by zero for 1
CONTEXT:  PL/pgSQL function safe_div(numeric,numeric) line 4 at RAISE
```

Функция, возвращающая таблицу:

```sql
BEGIN;
CREATE FUNCTION top_customers(n int) RETURNS TABLE (customer_id int, revenue numeric)
LANGUAGE sql STABLE AS $$
    SELECT customer_id, sum(total_amount) FROM orders
    WHERE status = 'delivered'
    GROUP BY customer_id ORDER BY sum(total_amount) DESC, customer_id LIMIT n
$$;
SELECT * FROM top_customers(3);
ROLLBACK;
```

Результат:

```text
 customer_id |  revenue
-------------+------------
           1 | 9848654.59
           2 | 3046164.65
           3 | 2183039.82
(3 rows)
```

Триггер аудита и автоматическое поле `updated_at`:

```sql
BEGIN;
CREATE TEMP TABLE t_prod (id int PRIMARY KEY, price numeric NOT NULL, updated_at timestamptz);
CREATE TEMP TABLE t_audit (id serial, product_id int, old_price numeric, new_price numeric);

CREATE FUNCTION trg_prod() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    NEW.updated_at := now();
    IF NEW.price IS DISTINCT FROM OLD.price THEN
        INSERT INTO t_audit (product_id, old_price, new_price) VALUES (OLD.id, OLD.price, NEW.price);
    END IF;
    RETURN NEW;
END $$;

CREATE TRIGGER prod_audit BEFORE UPDATE ON t_prod FOR EACH ROW EXECUTE FUNCTION trg_prod();

INSERT INTO t_prod VALUES (1, 10, NULL), (2, 20, NULL);
UPDATE t_prod SET price = 12 WHERE id = 1;
UPDATE t_prod SET price = 20 WHERE id = 2;
SELECT id, price, updated_at IS NOT NULL AS touched FROM t_prod ORDER BY id;
SELECT product_id, old_price, new_price FROM t_audit;
ROLLBACK;
```

Результат:

```text
INSERT 0 2
UPDATE 1
UPDATE 1
 id | price | touched
----+-------+---------
  1 |    12 | t
  2 |    20 | t
(2 rows)

 product_id | old_price | new_price
------------+-----------+-----------
          1 |        10 |        12
(1 row)
```

## Упражнения

### 1. Представление «активные товары категории»
Создай представление `v_active_products` с колонками `id`, `name`, `price`, `category` (название категории) для активных товаров и выведи 3 самых дорогих.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE VIEW v_active_products AS
SELECT p.id, p.name, p.price, c.name AS category
FROM products p JOIN categories c ON c.id = p.category_id
WHERE p.active;
SELECT * FROM v_active_products ORDER BY price DESC, id LIMIT 3;
ROLLBACK;
```

Результат:

```text
  id  |     name     | price  | category
------+--------------+--------+----------
  382 | Product 382  | 999.44 | Leaf 10
  975 | Product 975  | 999.00 | Leaf 13
 8084 | Product 8084 | 998.87 | Leaf 7
(3 rows)
```

Представление — «именованный запрос»: условия можно добавлять и после него (`WHERE category = ...`), индексы базовых таблиц работают.
</details>

### 2. Функция скидки
Напиши `discount(price numeric, pct int) RETURNS numeric` (`price * (100 - pct) / 100`, округление до копеек, `pct` вне 0..100 — ошибка) и примени её к первым 3 товарам.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE FUNCTION discount(price numeric, pct int) RETURNS numeric LANGUAGE plpgsql IMMUTABLE AS $$
BEGIN
    IF pct NOT BETWEEN 0 AND 100 THEN
        RAISE EXCEPTION 'pct out of range: %', pct;
    END IF;
    RETURN round(price * (100 - pct) / 100, 2);
END $$;
SELECT id, price, discount(price, 15) AS sale FROM products ORDER BY id LIMIT 3;
ROLLBACK;
```

Результат:

```text
 id | price  |  sale
----+--------+--------
  1 | 485.00 | 412.25
  2 | 293.70 | 249.65
  3 | 499.81 | 424.84
(3 rows)
```
</details>

### 3. Триггер: запрет отрицательного остатка
Для временной таблицы `t_stock(sku, qty)` напиши триггер `BEFORE UPDATE`, который запрещает уменьшать `qty` ниже нуля с понятным сообщением. (Сравни с `CHECK (qty >= 0)`.)

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_stock (sku text PRIMARY KEY, qty int NOT NULL);
INSERT INTO t_stock VALUES ('A', 2);

CREATE FUNCTION trg_no_negative() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.qty < 0 THEN
        RAISE EXCEPTION 'not enough stock for %: have %, need %', OLD.sku, OLD.qty, OLD.qty - NEW.qty;
    END IF;
    RETURN NEW;
END $$;
CREATE TRIGGER stock_check BEFORE UPDATE ON t_stock FOR EACH ROW EXECUTE FUNCTION trg_no_negative();

UPDATE t_stock SET qty = qty - 1 WHERE sku = 'A';
UPDATE t_stock SET qty = qty - 5 WHERE sku = 'A';
ROLLBACK;
```

Результат:

```text
INSERT 0 1
UPDATE 1
ERROR:  not enough stock for A: have 1, need 5
CONTEXT:  PL/pgSQL function trg_no_negative() line 4 at RAISE
```

Для простого правила достаточно `CHECK (qty >= 0)`: он декларативнее и быстрее. Триггер оправдан, когда нужно сообщение с контекстом или проверка по другим таблицам.
</details>

### 4. Материализованное представление и устаревание
Покажи, что материализованное представление **не обновляется** само: создай его над таблицей, созданной внутри транзакции (материализованное представление не может опираться на временные таблицы),, добавь в таблицу строки и сравни число в представлении с реальным до и после `REFRESH`.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TABLE tmp_events (id int PRIMARY KEY);
INSERT INTO tmp_events VALUES (1), (2), (3);
CREATE MATERIALIZED VIEW mv_events_count AS SELECT count(*) AS n FROM tmp_events;
INSERT INTO tmp_events VALUES (4), (5);
SELECT (SELECT n FROM mv_events_count) AS cached, (SELECT count(*) FROM tmp_events) AS actual;
REFRESH MATERIALIZED VIEW mv_events_count;
SELECT (SELECT n FROM mv_events_count) AS after_refresh;
ROLLBACK;
```

Результат:

```text
INSERT 0 3
SELECT 1
INSERT 0 2
 cached | actual
--------+--------
      3 |      5
(1 row)

REFRESH MATERIALIZED VIEW
 after_refresh
---------------
             5
(1 row)
```
</details>

### 5. Процедура
Создай процедуру `archive_orders(max_id int)`, которая переносит заказы с `id <= max_id` и статусом `cancelled` из временной копии в архивную временную таблицу и печатает количество через `RAISE NOTICE`. Вызови её через `CALL`.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_orders  AS SELECT id, status FROM orders WHERE id <= 100;
CREATE TEMP TABLE t_archive (LIKE t_orders);

CREATE PROCEDURE archive_orders(max_id int) LANGUAGE plpgsql AS $$
DECLARE moved int;
BEGIN
    WITH moved_rows AS (
        DELETE FROM t_orders WHERE id <= max_id AND status = 'cancelled' RETURNING id, status
    )
    INSERT INTO t_archive SELECT * FROM moved_rows;
    GET DIAGNOSTICS moved = ROW_COUNT;
    RAISE NOTICE 'archived % orders', moved;
END $$;

CALL archive_orders(100);
SELECT (SELECT count(*) FROM t_archive) AS archived, (SELECT count(*) FROM t_orders) AS left;
ROLLBACK;
```

Результат:

```text
SELECT 100
NOTICE:  archived 15 orders
CALL
 archived | left
----------+------
       15 |   85
(1 row)
```

`DELETE ... RETURNING` внутри `WITH` переносит строки одним оператором: удаление и вставка атомарны.
</details>
