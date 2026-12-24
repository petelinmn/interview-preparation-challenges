# Урок 1. Запросы `SELECT`: фильтры, сортировка, страницы

Время: ~40 минут. Схема и запуск базы: [README](../README.md). Выполняй запросы в `psql` (`docker exec -it learn-postgres psql -U admin -d shop`). Числа в тексте сняты на данных из [init.sql](../database/init.sql).

## C# → SQL

| LINQ / EF Core | SQL |
|---|---|
| `db.Customers` | `FROM customers` |
| `.Where(c => c.IsVip && c.CountryCode == "DE")` | `WHERE is_vip AND country_code = 'DE'` |
| `.Select(c => new { c.Id, c.Email })` | `SELECT id, email` |
| `.OrderBy(x).ThenByDescending(y)` | `ORDER BY x, y DESC` |
| `.Skip(20).Take(10)` | `LIMIT 10 OFFSET 20` |
| `.Distinct()` | `SELECT DISTINCT ...` |
| `ids.Contains(c.Id)` | `id IN (1, 2, 3)` |
| `c.Name.StartsWith("Ann")` | `name LIKE 'Ann%'` |
| `&&`, `\|\|`, `!` | `AND`, `OR`, `NOT` |
| `==`, `!=` | `=`, `<>` |
| `a + b` для строк | `a \|\| b` |
| `(int)x`, `Convert.ToInt32` | `x::int`, `CAST(x AS int)` |

## Главное

**SQL декларативен.** Ты описываешь, **какие строки** нужны, а не как их искать: способ выбирает планировщик (урок 10).

**Порядок выполнения не равен порядку записи.** Логически: `FROM` → `WHERE` → `GROUP BY` → `HAVING` → `SELECT` → `DISTINCT` → `ORDER BY` → `LIMIT`. Поэтому псевдоним из `SELECT` можно использовать в `ORDER BY`, но **нельзя в `WHERE`** (на этом шаге его ещё нет).

**Без `ORDER BY` порядок строк не определён.** Он может совпадать с порядком вставки сегодня и измениться завтра (после `UPDATE`, `VACUUM`, другого плана). В любом запросе с `LIMIT` и в любом тесте добавляй `ORDER BY` по уникальному набору колонок.

**Литералы и имена.** Строки — в **одинарных** кавычках (`'DE'`, внутри кавычка удваивается: `'O''Brien'`). Двойные кавычки — для имён объектов (`"order"`). Неэкранированные имена приводятся к нижнему регистру: `Customers` = `customers`.

**Равенство.** `=` для сравнения (одно `=`, не `==`), `<>` или `!=` для «не равно». Регистр в строках **учитывается**: `'de' <> 'DE'`; для поиска без регистра — `ILIKE` или `lower(x) = lower(y)`.

**`LIKE`:** `%` — любая подстрока, `_` — один символ. `ILIKE` — без учёта регистра. Подстановочные знаки внутри данных экранируй: `LIKE 'a\_b'`.

**Страницы.** `LIMIT/OFFSET` читает и выбрасывает все пропущенные строки: на большой странице медленно. Для «ленты» используй **keyset-пагинацию**: `WHERE id > :last_id ORDER BY id LIMIT 20` (с индексом выбирает за миллисекунды).

**Параметры.** Никогда не склеивай SQL из строк пользователя (SQL-инъекция). В .NET: `command.Parameters.AddWithValue("id", id)` в Npgsql, `@id` в Dapper, `FromSqlInterpolated` в EF Core. В `psql` для опытов: `\set id 42` и `:id`.

## Примеры

Первые клиенты из Германии:

```sql
SELECT id, email, city
FROM customers
WHERE country_code = 'DE'
ORDER BY id
LIMIT 3;
```

Результат:

```text
 id |       email        |   city
----+--------------------+----------
  5 | user5@example.com  | City 263
 13 | user13@example.com | City 59
 20 | user20@example.com | City 47
(3 rows)
```

Вычисляемые колонки и псевдонимы. `AS` необязателен, но читается лучше:

```sql
SELECT id,
       price,
       round(price * 1.2, 2)  AS price_with_vat,
       upper(sku)             AS sku_up,
       name || ' (#' || id || ')' AS label
FROM products
ORDER BY id
LIMIT 3;
```

Результат:

```text
 id | price  | price_with_vat |   sku_up   |     label
----+--------+----------------+------------+----------------
  1 | 485.00 |         582.00 | SKU-000001 | Product 1 (#1)
  2 | 293.70 |         352.44 | SKU-000002 | Product 2 (#2)
  3 | 499.81 |         599.77 | SKU-000003 | Product 3 (#3)
(3 rows)
```

`IN`, `BETWEEN`, `LIKE`, `DISTINCT` вместе:

```sql
SELECT DISTINCT status
FROM orders
WHERE status IN ('paid', 'shipped')
ORDER BY status;
```

Результат:

```text
 status
---------
 paid
 shipped
(2 rows)
```

```sql
SELECT count(*) AS cheap_active
FROM products
WHERE active AND price BETWEEN 10 AND 20;
```

Результат:

```text
 cheap_active
--------------
          682
(1 row)
```

`BETWEEN` включает обе границы. Псевдоним нельзя использовать в `WHERE`:

```sql
SELECT price * 2 AS double_price FROM products WHERE double_price > 100;
```

Результат:

```text
ERROR:  column "double_price" does not exist
LINE 1: ...ECT price * 2 AS double_price FROM products WHERE double_pri...
                                                             ^
```

## Упражнения

### 1. Дорогие активные товары
Выведи `id`, `name`, `price` пяти самых дорогих **активных** товаров. При равных ценах сначала меньший `id`.

<details><summary>Решение</summary>

```sql
SELECT id, name, price
FROM products
WHERE active
ORDER BY price DESC, id
LIMIT 5;
```

Результат:

```text
  id  |     name     | price
------+--------------+--------
  382 | Product 382  | 999.44
  975 | Product 975  | 999.00
 8084 | Product 8084 | 998.87
 7197 | Product 7197 | 998.02
 8564 | Product 8564 | 997.11
(5 rows)
```

`ORDER BY price DESC, id` делает порядок детерминированным: без второй колонки при равных ценах строки могли бы меняться местами от запуска к запуску.
</details>

### 2. Клиенты по шаблону
Сколько клиентов имеют `email`, начинающийся с `user99` (то есть `user99@...`, `user990@...`, `user9999@...`)? Затем — сколько из них имеют `id` ровно из двух цифр.

<details><summary>Решение</summary>

```sql
SELECT count(*) AS with_prefix,
       count(*) FILTER (WHERE id BETWEEN 10 AND 99) AS two_digit_ids
FROM customers
WHERE email LIKE 'user99%';
```

Результат:

```text
 with_prefix | two_digit_ids
-------------+---------------
        1111 |             1
(1 row)
```

`FILTER (WHERE ...)` — условный подсчёт внутри одного прохода (подробно в уроке 3). Для `id = 99` адрес `user99@example.com` подходит под шаблон `user99%`.
</details>

### 3. Заказы весны 2024 с отправкой
Сколько заказов создано с 1 марта 2024 (включительно) по 1 июня 2024 (не включая) и имеют заполненную дату отправки `shipped_at`?

<details><summary>Решение</summary>

```sql
SELECT count(*) AS shipped_in_spring
FROM orders
WHERE created_at >= '2024-03-01'
  AND created_at <  '2024-06-01'
  AND shipped_at IS NOT NULL;
```

Результат:

```text
 shipped_in_spring
-------------------
             52440
(1 row)
```

Для диапазона дат используй полуоткрытый интервал `>= начало AND < конец`: он не теряет последний день с временем после полуночи (как `BETWEEN ... '2024-05-31'` теряет `2024-05-31 15:00`). `IS NOT NULL` — единственный способ проверить NULL (урок 2).
</details>

### 4. Страница списка
Покажи **вторую** страницу списка клиентов по 5 штук, отсортированного по убыванию `created_at` (при равных — по `id`): сначала через `OFFSET`, затем через keyset-условие, зная последнюю строку первой страницы.

<details><summary>Решение</summary>

```sql
-- первая страница: запоминаем последнюю строку (created_at, id)
SELECT id, created_at FROM customers ORDER BY created_at DESC, id LIMIT 5;
```

Результат:

```text
  id   |          created_at
-------+-------------------------------
 82744 | 2024-09-26 23:47:47.565306+00
 17883 | 2024-09-26 23:45:11.028288+00
 40664 | 2024-09-26 23:39:07.058456+00
 95793 | 2024-09-26 23:12:45.861092+00
 75085 | 2024-09-26 22:38:46.741549+00
(5 rows)
```

```sql
-- OFFSET: читает и выбрасывает первые 5 строк
SELECT id, created_at FROM customers ORDER BY created_at DESC, id LIMIT 5 OFFSET 5;
```

Результат:

```text
  id   |          created_at
-------+-------------------------------
 84448 | 2024-09-26 22:18:41.453716+00
 50757 | 2024-09-26 21:56:42.110029+00
 61909 | 2024-09-26 21:48:19.185482+00
  1031 | 2024-09-26 21:47:24.296416+00
 10063 | 2024-09-26 21:46:34.291285+00
(5 rows)
```

Keyset: вместо пропуска строк условие на последнюю строку предыдущей страницы. Для сортировки `created_at DESC, id ASC` (направления разные) пара-сравнение `(a, b) < (x, y)` не подходит, поэтому условие записывается явно:

```sql
WITH last AS (SELECT created_at, id FROM customers ORDER BY created_at DESC, id LIMIT 1 OFFSET 4)
SELECT c.id, c.created_at
FROM customers c, last
WHERE c.created_at < last.created_at OR (c.created_at = last.created_at AND c.id > last.id)
ORDER BY c.created_at DESC, c.id
LIMIT 5;
```

Результат:

```text
  id   |          created_at
-------+-------------------------------
 84448 | 2024-09-26 22:18:41.453716+00
 50757 | 2024-09-26 21:56:42.110029+00
 61909 | 2024-09-26 21:48:19.185482+00
  1031 | 2024-09-26 21:47:24.296416+00
 10063 | 2024-09-26 21:46:34.291285+00
(5 rows)
```

Этот вариант совпадает с `OFFSET 5`, но не читает пропущенные строки (с индексом `(created_at DESC, id)` — мгновенно).
</details>

### 5. Опечатка в псевдониме
Объясни и исправь: `SELECT id, price * 2 AS p FROM products WHERE p > 1000 ORDER BY p LIMIT 3;`

<details><summary>Решение</summary>

```sql
SELECT id, price * 2 AS p FROM products WHERE p > 1000 ORDER BY p LIMIT 3;
```

Результат:

```text
ERROR:  column "p" does not exist
LINE 1: SELECT id, price * 2 AS p FROM products WHERE p > 1000 ORDER...
                                                      ^
```

`WHERE` выполняется до `SELECT`, и псевдонима `p` ещё нет. Повтори выражение (или оберни в подзапрос), а в `ORDER BY` псевдоним допустим:

```sql
SELECT id, price * 2 AS p
FROM products
WHERE price * 2 > 1000
ORDER BY p, id
LIMIT 3;
```

Результат:

```text
  id  |    p
------+---------
 4496 | 1000.92
  565 | 1001.10
 9897 | 1001.74
(3 rows)
```
</details>
