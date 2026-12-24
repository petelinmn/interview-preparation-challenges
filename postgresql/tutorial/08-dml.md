# Урок 8. `INSERT`, `UPDATE`, `DELETE`, `UPSERT`

Время: ~45 минут. Схема и запуск: [README](../README.md). Подробнее: [08-data-modification.md](../exercises/08-data-modification.md).

Все примеры меняют данные, поэтому выполняются **в транзакции с откатом** (`BEGIN ... ROLLBACK`) или над временными таблицами. Проделывай так же: сначала репетируй изменение без фиксации.

## C# → SQL

| EF Core / ADO.NET | SQL |
|---|---|
| `db.Add(entity); SaveChanges()` | `INSERT INTO t (a, b) VALUES (...)` |
| `AddRange(list)` | `INSERT ... VALUES (...), (...), (...)` или `INSERT ... SELECT` |
| получить `Id` после вставки | `INSERT ... RETURNING id` |
| `entity.Name = "x"; SaveChanges()` | `UPDATE t SET name = 'x' WHERE id = 1` |
| `ExecuteUpdate`, `ExecuteDelete` | `UPDATE ... WHERE`, `DELETE ... WHERE` |
| `AddOrUpdate`, «upsert» | `INSERT ... ON CONFLICT (key) DO UPDATE` |
| `Remove(entity)` | `DELETE FROM t WHERE id = ...` |
| `TRUNCATE` через ORM — нет | `TRUNCATE t` (быстро, без `WHERE`) |
| `SaveChanges` в транзакции | `BEGIN; ...; COMMIT;` |

## Главное

**`UPDATE` и `DELETE` без `WHERE` меняют все строки.** Перед выполнением запиши то же условие в `SELECT`, проверь число строк, затем меняй. В `psql` включай транзакцию вручную (`BEGIN`), проверяй результат и только потом `COMMIT`/`ROLLBACK`. Команда сообщает число изменённых строк (`UPDATE 3`).

**`RETURNING`** возвращает изменённые строки (в том числе сгенерированные `id`) без отдельного `SELECT`: работает с `INSERT`, `UPDATE`, `DELETE`.

**`UPDATE ... FROM`** обновляет по данным другой таблицы; `DELETE ... USING` — удаляет по соединению. Всегда проверяй, что на строку приходится **одна** подходящая строка источника, иначе значение берётся произвольное.

**Upsert:** `INSERT ... ON CONFLICT (колонка) DO UPDATE SET ... = EXCLUDED....` (`EXCLUDED` — строка, которую пытались вставить) или `DO NOTHING`. Нужен уникальный индекс/ограничение по `(колонка)`. Атомарно и безопасно для конкурентных вставок, в отличие от «сначала `SELECT`, потом `INSERT`». PostgreSQL 15+ имеет и стандартный `MERGE`.

**`INSERT ... SELECT`** копирует данные одним запросом, **`CREATE TABLE ... AS SELECT`** создаёт таблицу из запроса.

**Пакетные вставки быстрее построчных:** `VALUES` с многими строками в одном запросе, `COPY` для больших загрузок.

**Тип `serial`/`GENERATED ... AS IDENTITY`** сам выдаёт `id` (подробнее урок 9). Значения последовательностей **не откатываются**: после `ROLLBACK` в нумерации остаются дыры, это нормально.

**Удаление родителя при внешних ключах:** по умолчанию запрещено, если есть дети (`ON DELETE NO ACTION`); можно задать `CASCADE` (удалять детей), `SET NULL`, `RESTRICT` (урок 9).

**Безопасная практика:** мягкое удаление (`deleted_at`), `UPDATE ... RETURNING` для проверки, `WHERE id = ANY($1)` с параметрами, а не конкатенация.

## Примеры

Временная таблица и вставка с `RETURNING`:

```sql
BEGIN;
CREATE TEMP TABLE t_customers AS SELECT id, email, is_vip FROM customers WHERE id <= 5;

INSERT INTO t_customers (id, email, is_vip)
VALUES (1001, 'new1@example.com', false),
       (1002, 'new2@example.com', true)
RETURNING id, email;

UPDATE t_customers SET is_vip = true WHERE id <= 3 RETURNING id, is_vip;
ROLLBACK;
```

Результат:

```text
SELECT 5
  id  |      email
------+------------------
 1001 | new1@example.com
 1002 | new2@example.com
(2 rows)

INSERT 0 2
 id | is_vip
----+--------
  1 | t
  2 | t
  3 | t
(3 rows)

UPDATE 3
```

`UPDATE ... FROM` и `DELETE ... USING`:

```sql
BEGIN;
CREATE TEMP TABLE t_orders AS SELECT id, customer_id, status, total_amount FROM orders WHERE id <= 8;
CREATE TEMP TABLE t_fix (id int, new_status text);
INSERT INTO t_fix VALUES (1, 'cancelled'), (2, 'paid');

UPDATE t_orders o SET status = f.new_status FROM t_fix f WHERE f.id = o.id RETURNING o.id, o.status;

DELETE FROM t_orders o USING t_fix f WHERE f.id = o.id AND f.new_status = 'cancelled' RETURNING o.id;
SELECT count(*) AS left FROM t_orders;
ROLLBACK;
```

Результат:

```text
SELECT 8
INSERT 0 2
 id |  status
----+-----------
  1 | cancelled
  2 | paid
(2 rows)

UPDATE 2
 id
----
  1
(1 row)

DELETE 1
 left
------
    7
(1 row)
```

Upsert:

```sql
BEGIN;
CREATE TEMP TABLE t_stock (sku text PRIMARY KEY, qty int NOT NULL);
INSERT INTO t_stock VALUES ('A', 10), ('B', 5);

INSERT INTO t_stock (sku, qty) VALUES ('A', 3), ('C', 7)
ON CONFLICT (sku) DO UPDATE SET qty = t_stock.qty + EXCLUDED.qty
RETURNING sku, qty;

INSERT INTO t_stock VALUES ('B', 99) ON CONFLICT (sku) DO NOTHING;
SELECT * FROM t_stock ORDER BY sku;
ROLLBACK;
```

Результат:

```text
INSERT 0 2
 sku | qty
-----+-----
 A   |  13
 C   |   7
(2 rows)

INSERT 0 2
INSERT 0 0
 sku | qty
-----+-----
 A   |  13
 B   |   5
 C   |   7
(3 rows)
```

Откат возвращает всё: основная таблица не тронута.

```sql
SELECT count(*) AS customers_total FROM customers;
```

Результат:

```text
 customers_total
-----------------
          100000
(1 row)
```

## Упражнения

### 1. Вставка с получением `id`
Во временной таблице `t_cat (id serial PRIMARY KEY, name text NOT NULL)` создай две категории одной командой и выведи присвоенные `id`.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_cat (id serial PRIMARY KEY, name text NOT NULL);
INSERT INTO t_cat (name) VALUES ('Books'), ('Games') RETURNING id, name;
ROLLBACK;
```

Результат:

```text
 id | name
----+-------
  1 | Books
  2 | Games
(2 rows)

INSERT 0 2
```

`id` не указан: его выдаёт последовательность. `RETURNING` избавляет от второго запроса.
</details>

### 2. Массовое обновление цен
Во временной копии товаров подними цену на 10% всем активным товарам категории 240, округли до 2 знаков, выведи число изменённых строк и суммарную цену до и после. Затем откати.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_products AS SELECT id, category_id, price, active FROM products;
SELECT count(*) AS target_rows, sum(price) AS before FROM t_products WHERE category_id = 240 AND active;
UPDATE t_products SET price = round(price * 1.10, 2) WHERE category_id = 240 AND active;
SELECT sum(price) AS after FROM t_products WHERE category_id = 240 AND active;
ROLLBACK;
```

Результат:

```text
SELECT 10000
 target_rows |  before
-------------+----------
         138 | 37117.32
(1 row)

UPDATE 138
  after
----------
 40829.14
(1 row)
```

Сначала `SELECT` с тем же условием показывает, сколько строк затронет `UPDATE` (вторая строка тега `UPDATE n` совпадёт с `target_rows`).
</details>

### 3. Upsert счётчика
Таблица `t_visits(page text PRIMARY KEY, hits int)`. Три раза «зарегистрируй» посещение страницы `/home` и один раз `/about` одной командой `INSERT ... ON CONFLICT`; в конце выведи таблицу.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_visits (page text PRIMARY KEY, hits int NOT NULL);
INSERT INTO t_visits VALUES ('/home', 1) ON CONFLICT (page) DO UPDATE SET hits = t_visits.hits + 1;
INSERT INTO t_visits VALUES ('/home', 1) ON CONFLICT (page) DO UPDATE SET hits = t_visits.hits + 1;
INSERT INTO t_visits VALUES ('/home', 1) ON CONFLICT (page) DO UPDATE SET hits = t_visits.hits + 1;
INSERT INTO t_visits VALUES ('/about', 1) ON CONFLICT (page) DO UPDATE SET hits = t_visits.hits + 1;
SELECT * FROM t_visits ORDER BY page;
ROLLBACK;
```

Результат:

```text
INSERT 0 1
INSERT 0 1
INSERT 0 1
INSERT 0 1
  page  | hits
--------+------
 /about |    1
 /home  |    3
(2 rows)
```

Так счётчики увеличиваются атомарно даже при параллельных запросах; схема «`SELECT`, потом `UPDATE` или `INSERT`» даёт гонки.
</details>

### 4. Удаление дубликатов
Во временной таблице лежат клиенты 1–10 и копии клиентов 1–3 с `id + 1000`. Удали копии (оставь наименьший `id` для каждого `email`) и выведи число оставшихся строк.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_dup AS SELECT id, email FROM customers WHERE id <= 10;
INSERT INTO t_dup SELECT id + 1000, email FROM customers WHERE id <= 3;
SELECT count(*) AS before FROM t_dup;
DELETE FROM t_dup
WHERE id IN (SELECT id FROM (SELECT id, row_number() OVER (PARTITION BY email ORDER BY id) AS rn FROM t_dup) x WHERE rn > 1);
SELECT count(*) AS after FROM t_dup;
ROLLBACK;
```

Результат:

```text
SELECT 10
INSERT 0 3
 before
--------
     13
(1 row)

DELETE 3
 after
-------
    10
(1 row)
```
</details>

### 5. `DELETE ... RETURNING` как «очередь»
Из временной таблицы задач (`id`, `status`) возьми и удали две задачи со статусом `new` с наименьшими `id`, вернув удалённые строки (шаблон «взять следующую задачу»).

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_jobs AS SELECT id, status FROM orders WHERE id <= 40;
DELETE FROM t_jobs
WHERE id IN (SELECT id FROM t_jobs WHERE status = 'new' ORDER BY id LIMIT 2)
RETURNING id, status;
ROLLBACK;
```

Результат:

```text
SELECT 40
 id | status
----+--------
  5 | new
 17 | new
(2 rows)

DELETE 2
```

В реальной очереди подзапрос дополняют `FOR UPDATE SKIP LOCKED`, чтобы параллельные обработчики не брали одну задачу (урок 11).
</details>
