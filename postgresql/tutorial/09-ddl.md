# Урок 9. Таблицы, типы и ограничения

Время: ~50 минут. Схема и запуск: [README](../README.md). Подробнее: [11-constraints-ddl.md](../exercises/11-constraints-ddl.md).

Объекты создаются как временные (`TEMP`) или внутри транзакции с откатом: PostgreSQL умеет откатывать и DDL.

## C# → SQL

| EF Core / .NET | SQL |
|---|---|
| `[Key]`, `Id` | `PRIMARY KEY` |
| `[Required]` | `NOT NULL` |
| `[MaxLength(100)]` | `varchar(100)` или `CHECK (length(x) <= 100)` |
| `[Index(IsUnique = true)]` | `UNIQUE` / `CREATE UNIQUE INDEX` |
| `HasOne().WithMany().HasForeignKey()` | `REFERENCES parent(id)` |
| `OnDelete(DeleteBehavior.Cascade)` | `ON DELETE CASCADE` |
| `HasDefaultValue(0)`, `HasDefaultValueSql("now()")` | `DEFAULT 0`, `DEFAULT now()` |
| `ValueGeneratedOnAdd()` | `GENERATED ALWAYS AS IDENTITY` |
| `HasCheckConstraint` | `CHECK (qty > 0)` |
| миграции (`dotnet ef migrations`) | `CREATE TABLE`, `ALTER TABLE ...` (скрипты миграций) |
| `enum` | `CHECK (status IN (...))` или `CREATE TYPE ... AS ENUM` |
| `Guid` | `uuid DEFAULT gen_random_uuid()` |
| `DbContext` | схема (`CREATE SCHEMA`), роль/пользователь |

## Главное

**Ограничения защищают данные там, где их нельзя обойти.** Приложение может содержать баги и быть не единственным клиентом; уникальность, обязательность и связи проверяет база:
* `PRIMARY KEY` = `NOT NULL` + `UNIQUE`; одна на таблицу (может быть составной);
* `NOT NULL` — запрет `NULL`; ставь по умолчанию, `NULL` допускай осознанно;
* `UNIQUE` — запрет дубликатов (`NULL` не равны друг другу, поэтому несколько `NULL` допустимы);
* `CHECK (условие)` — произвольное условие строки; `NULL` в условии считается прохождением (проверка отсекает только `false`);
* `FOREIGN KEY ... REFERENCES` — ссылка на существующую строку; поведение при удалении: `NO ACTION` (по умолчанию), `RESTRICT`, `CASCADE`, `SET NULL`.

**Первичный ключ.** Современно: `id bigint GENERATED ALWAYS AS IDENTITY` (вместо устаревшего `serial`); для распределённых идентификаторов — `uuid`. Естественные ключи (email) меняются, суррогатные — нет; естественное свойство при этом закрывай `UNIQUE`.

**Типы:** `integer`/`bigint` для чисел; `numeric(12,2)` для денег; `text`; `boolean`; `timestamptz`; `date`; `jsonb`; `uuid`. Не храни деньги в `float` и даты в `text`.

**Внешние ключи не создают индекс на дочерней колонке.** Добавляй `CREATE INDEX` на FK, если по ней соединяют или удаляют родителей (иначе `DELETE` родителя сканирует всю дочернюю таблицу).

**`ALTER TABLE`:** `ADD COLUMN`, `DROP COLUMN`, `ALTER COLUMN ... TYPE`, `SET NOT NULL`, `ADD CONSTRAINT`. Добавление `NOT NULL`-колонки без значения по умолчанию к непустой таблице падает; `ADD COLUMN ... DEFAULT const` в PostgreSQL 11+ мгновенно (не переписывает таблицу). Операции с блокировками на большой таблице планируй вне пика.

**`DROP TABLE ... CASCADE`** удаляет и зависимые объекты — используй с осторожностью.

## Примеры

Таблица с ограничениями и нарушениями (ошибки показаны как есть):

```sql
BEGIN;
CREATE TEMP TABLE t_user (
    id     bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    email  text NOT NULL UNIQUE,
    age    int CHECK (age >= 0),
    status text NOT NULL DEFAULT 'new' CHECK (status IN ('new', 'active', 'blocked'))
);
INSERT INTO t_user (email, age) VALUES ('a@x.io', 30);
INSERT INTO t_user (email, age) VALUES ('a@x.io', 31);
ROLLBACK;
```

Результат:

```text
INSERT 0 1
ERROR:  duplicate key value violates unique constraint "t_user_email_key"
DETAIL:  Key (email)=(a@x.io) already exists.
```

```sql
BEGIN;
CREATE TEMP TABLE t_user (
    id     bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    email  text NOT NULL UNIQUE,
    age    int CHECK (age >= 0),
    status text NOT NULL DEFAULT 'new' CHECK (status IN ('new', 'active', 'blocked'))
);
INSERT INTO t_user (email, age) VALUES ('b@x.io', -5);
ROLLBACK;
```

Результат:

```text
ERROR:  new row for relation "t_user" violates check constraint "t_user_age_check"
DETAIL:  Failing row contains (1, b@x.io, -5, new).
```

Внешний ключ и поведение при удалении. После ошибки транзакция «сломана», поэтому неудачную команду обёрнуто в `SAVEPOINT` (см. упражнение 1):

```sql
BEGIN;
CREATE TEMP TABLE t_parent (id int PRIMARY KEY);
CREATE TEMP TABLE t_child (id int PRIMARY KEY, parent_id int NOT NULL REFERENCES t_parent(id) ON DELETE CASCADE);
INSERT INTO t_parent VALUES (1), (2);
INSERT INTO t_child VALUES (10, 1), (11, 1), (12, 2);
SAVEPOINT before_bad_insert;
INSERT INTO t_child VALUES (13, 99);
ROLLBACK TO before_bad_insert;
DELETE FROM t_parent WHERE id = 1;
SELECT * FROM t_child ORDER BY id;
ROLLBACK;
```

Результат:

```text
INSERT 0 2
INSERT 0 3
ERROR:  insert or update on table "t_child" violates foreign key constraint "t_child_parent_id_fkey"
DETAIL:  Key (parent_id)=(99) is not present in table "t_parent".
DELETE 1
 id | parent_id
----+-----------
 12 |         2
(1 row)
```

`ALTER TABLE`:

```sql
BEGIN;
CREATE TEMP TABLE t_item (id int PRIMARY KEY, name text);
INSERT INTO t_item VALUES (1, 'a'), (2, NULL);
ALTER TABLE t_item ADD COLUMN qty int NOT NULL DEFAULT 0;
ALTER TABLE t_item ADD CONSTRAINT qty_nonneg CHECK (qty >= 0);
SELECT * FROM t_item ORDER BY id;
ROLLBACK;
```

Результат:

```text
INSERT 0 2
 id | name | qty
----+------+-----
  1 | a    |   0
  2 |      |   0
(2 rows)
```

Каталог: какие ограничения у реальной таблицы `orders`:

```sql
SELECT conname, contype, pg_get_constraintdef(oid) AS definition
FROM pg_constraint
WHERE conrelid = 'orders'::regclass
ORDER BY conname;
```

Результат:

```text
         conname         | contype |                     definition
-------------------------+---------+----------------------------------------------------
 orders_customer_id_fkey | f       | FOREIGN KEY (customer_id) REFERENCES customers(id)
 orders_pkey             | p       | PRIMARY KEY (id)
(2 rows)
```

## Упражнения

### 1. Таблица товаров склада
Создай временную таблицу `t_stock`: `sku` (текст, первичный ключ, не короче 3 символов), `qty` (целое, не отрицательное, по умолчанию 0), `price` (деньги, строго больше 0). Вставь корректную строку, затем строки, нарушающие по одному правилу, и убедись, что база их отвергает.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_stock (
    sku   text PRIMARY KEY CHECK (length(sku) >= 3),
    qty   int  NOT NULL DEFAULT 0 CHECK (qty >= 0),
    price numeric(10,2) NOT NULL CHECK (price > 0)
);
INSERT INTO t_stock (sku, price) VALUES ('ABC', 9.99);
SAVEPOINT s1;
INSERT INTO t_stock (sku, price) VALUES ('AB', 1);
ROLLBACK TO s1;
INSERT INTO t_stock (sku, qty, price) VALUES ('XYZ', -1, 1);
ROLLBACK TO s1;
INSERT INTO t_stock (sku, price) VALUES ('NEG', 0);
ROLLBACK TO s1;
SELECT * FROM t_stock;
ROLLBACK;
```

Результат:

```text
INSERT 0 1
ERROR:  new row for relation "t_stock" violates check constraint "t_stock_sku_check"
DETAIL:  Failing row contains (AB, 0, 1.00).
ERROR:  new row for relation "t_stock" violates check constraint "t_stock_qty_check"
DETAIL:  Failing row contains (XYZ, -1, 1.00).
ERROR:  new row for relation "t_stock" violates check constraint "t_stock_price_check"
DETAIL:  Failing row contains (NEG, 0, 0.00).
 sku | qty | price
-----+-----+-------
 ABC |   0 |  9.99
(1 row)
```

`SAVEPOINT` позволяет откатить только неудачную команду и продолжить транзакцию: без него любая ошибка в транзакции оставляет её в состоянии «aborted».
</details>

### 2. Составной ключ и уникальность
Таблица `t_enroll (student int, course int, grade int)`: пара (`student`, `course`) должна быть уникальна, `grade` от 1 до 5 или `NULL`. Вставь повторную пару и убедись в ошибке.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_enroll (
    student int NOT NULL,
    course  int NOT NULL,
    grade   int CHECK (grade BETWEEN 1 AND 5),
    PRIMARY KEY (student, course)
);
INSERT INTO t_enroll VALUES (1, 10, 5), (1, 11, NULL), (2, 10, 4);
INSERT INTO t_enroll VALUES (1, 10, 3);
ROLLBACK;
```

Результат:

```text
INSERT 0 3
ERROR:  duplicate key value violates unique constraint "t_enroll_pkey"
DETAIL:  Key (student, course)=(1, 10) already exists.
```

`NULL` в `grade` проходит `CHECK`: условие с `NULL` не равно `false`. Если оценка обязательна, нужен ещё `NOT NULL`.
</details>

### 3. Каскад или запрет
Для пары «родитель-ребёнок» покажи разницу `ON DELETE CASCADE` и `ON DELETE SET NULL` на одних и тех же данных.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_p (id int PRIMARY KEY);
CREATE TEMP TABLE t_c_cascade (id int PRIMARY KEY, p int REFERENCES t_p(id) ON DELETE CASCADE);
CREATE TEMP TABLE t_c_null    (id int PRIMARY KEY, p int REFERENCES t_p(id) ON DELETE SET NULL);
INSERT INTO t_p VALUES (1), (2);
INSERT INTO t_c_cascade VALUES (10, 1), (11, 2);
INSERT INTO t_c_null    VALUES (20, 1), (21, 2);
DELETE FROM t_p WHERE id = 1;
SELECT 'cascade' AS kind, id, p FROM t_c_cascade
UNION ALL
SELECT 'set null', id, p FROM t_c_null
ORDER BY kind, id;
ROLLBACK;
```

Результат:

```text
INSERT 0 2
INSERT 0 2
INSERT 0 2
DELETE 1
   kind   | id | p
----------+----+---
 cascade  | 11 | 2
 set null | 20 |
 set null | 21 | 2
(3 rows)
```
</details>

### 4. Изменение схемы
Добавь к таблице заказов копию `t_orders` (на основе 5 строк `orders`) колонку `priority int NOT NULL DEFAULT 1`, затем ограничение `CHECK (priority BETWEEN 1 AND 3)` и убедись, что вставка со значением 5 отвергается.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_orders AS SELECT id, status FROM orders WHERE id <= 5;
ALTER TABLE t_orders ADD COLUMN priority int NOT NULL DEFAULT 1;
ALTER TABLE t_orders ADD CONSTRAINT priority_range CHECK (priority BETWEEN 1 AND 3);
UPDATE t_orders SET priority = 5 WHERE id = 1;
ROLLBACK;
```

Результат:

```text
SELECT 5
ERROR:  new row for relation "t_orders" violates check constraint "priority_range"
DETAIL:  Failing row contains (1, delivered, 5).
```

`ADD COLUMN ... NOT NULL DEFAULT 1` заполняет существующие строки значением по умолчанию без ошибок.
</details>

### 5. Генерируемая колонка и значение по умолчанию
Создай временную таблицу `t_line(qty int, unit_price numeric(10,2), total numeric(12,2) GENERATED ALWAYS AS (qty * unit_price) STORED, created timestamptz DEFAULT now())`, вставь строку и выведи `total`. Попробуй вставить значение в `total` вручную.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_line (
    qty int NOT NULL,
    unit_price numeric(10,2) NOT NULL,
    total numeric(12,2) GENERATED ALWAYS AS (qty * unit_price) STORED,
    created timestamptz NOT NULL DEFAULT now()
);
INSERT INTO t_line (qty, unit_price) VALUES (3, 19.99);
SELECT qty, unit_price, total, created IS NOT NULL AS has_created FROM t_line;
INSERT INTO t_line (qty, unit_price, total) VALUES (1, 1, 100);
ROLLBACK;
```

Результат:

```text
INSERT 0 1
 qty | unit_price | total | has_created
-----+------------+-------+-------------
   3 |      19.99 | 59.97 | t
(1 row)

ERROR:  cannot insert a non-DEFAULT value into column "total"
DETAIL:  Column "total" is a generated column.
```

Генерируемая колонка вычисляется базой и не принимает значений, поэтому не может разойтись с данными.
</details>
