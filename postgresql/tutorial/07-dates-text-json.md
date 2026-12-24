# Урок 7. Даты, строки и `jsonb`

Время: ~50 минут. Схема и запуск: [README](../README.md). Подробнее: [07-jsonb-arrays-dates-text.md](../exercises/07-jsonb-arrays-dates-text.md).

## C# → SQL

| C# | PostgreSQL |
|---|---|
| `DateTime.UtcNow` | `now()` (момент начала транзакции), `clock_timestamp()` (реальное время) |
| `DateTime.Today`, `DateOnly` | `current_date`, тип `date` |
| `dt.AddDays(7)`, `TimeSpan` | `dt + interval '7 days'` |
| `(b - a).TotalDays` | `b::date - a::date` (число дней), `b - a` (`interval`) |
| `dt.ToString("yyyy-MM")` | `to_char(dt, 'YYYY-MM')` |
| `new DateTime(y, m, d)` | `make_date(y, m, d)`, `'2025-03-01'::date` |
| `dt.Year`, `dt.DayOfWeek` | `extract(year FROM dt)`, `extract(dow FROM dt)` |
| `new DateTime(dt.Year, dt.Month, 1)` | `date_trunc('month', dt)` |
| `str.Trim()`, `ToUpper()`, `Substring`, `Replace` | `trim(s)`, `upper(s)`, `substr(s, 2, 3)`, `replace(s, 'a', 'b')` |
| `str.Contains("x")` | `s LIKE '%x%'`, `position('x' IN s) > 0` |
| `Regex.IsMatch`, `Replace` | `s ~ 'pattern'`, `regexp_replace(s, p, r)` |
| `string.Split(',')` | `string_to_array(s, ',')`, `regexp_split_to_table` |
| `JsonDocument`, `JObject["a"]` | `doc->'a'` (jsonb), `doc->>'a'` (текст) |
| `Enumerable.Range(1, n)` | `generate_series(1, n)` |

## Главное

**`timestamptz` против `timestamp`.** `timestamptz` хранит абсолютный момент (внутри UTC) и показывает его в часовом поясе сеанса (`SHOW timezone`); `timestamp` — «часы на стене» без пояса. Для событий почти всегда нужен `timestamptz`. Приведение к `date` (`created_at::date`) использует часовой пояс сеанса: в отчётах задавай его явно (`created_at AT TIME ZONE 'UTC'`).

**Границы периода.** Выбирай интервал полуоткрытым: `>= начало AND < следующее начало`. Это работает для любого типа времени и индексируется (в отличие от `created_at::date = '2025-03-01'`, который оборачивает колонку в функцию и отключает индекс).

**`interval`.** `'1 month'`, `'2 days 3 hours'`; `date + integer` прибавляет дни; месяцы календарные (`'2025-01-31'::date + interval '1 month'` = `2025-02-28`). `age(a, b)` даёт «лет, месяцев, дней».

**`date_trunc`** округляет вниз до `'hour'`, `'day'`, `'week'` (понедельник), `'month'`, `'quarter'`, `'year'`; основа группировки по периодам. **`generate_series`** строит последовательность (чисел или дат) — полезно, чтобы получить строки для пустых периодов через `LEFT JOIN`.

**Строки.** Склейка `||` возвращает `NULL`, если любой аргумент `NULL`; `concat(a, b)` и `concat_ws(', ', a, b)` пропускают `NULL`. Регистр: `lower`, `upper`, `initcap`. Длина: `length` (символы), `octet_length` (байты). Позиции начинаются с 1. Регулярные выражения: `~` (совпадает), `~*` (без регистра), `regexp_match`, `regexp_replace(s, p, r, 'g')` (флаг `g` — все вхождения).

**`jsonb`** — бинарный JSON с индексами. `doc->'k'` возвращает `jsonb`, `doc->>'k'` — **текст** (нужно приводить: `(doc->>'weight_g')::int`); `#>`/`#>>` — по пути; `doc @> '{"color": "red"}'` — «содержит» (использует GIN-индекс); `doc ? 'key'` — ключ существует; `jsonb_each`, `jsonb_array_elements` разворачивают в строки; `jsonb_build_object(...)`, `jsonb_agg(...)` собирают. Отсутствующий ключ даёт `NULL`, а не ошибку.

**Массивы:** `ARRAY[1,2,3]`, `x = ANY(arr)`, `arr @> ARRAY[1]`, `unnest(arr)`, `array_agg(x)`; индексы с 1.

## Примеры

Периоды и округление:

```sql
SELECT date_trunc('month', timestamptz '2025-03-17 14:25:00+00') AS month_start,
       date_trunc('week',  timestamptz '2025-03-17 14:25:00+00') AS week_start,
       extract(dow FROM date '2025-03-17')                      AS dow,   -- 0 = воскресенье
       to_char(date '2025-03-17', 'YYYY-MM-DD Dy')              AS formatted,
       date '2025-03-17' - date '2025-01-01'                    AS days_between,
       date '2025-01-31' + interval '1 month'                   AS plus_month;
```

Результат:

```text
      month_start       |       week_start       | dow |   formatted    | days_between |     plus_month
------------------------+------------------------+-----+----------------+--------------+---------------------
 2025-03-01 00:00:00+00 | 2025-03-17 00:00:00+00 |   1 | 2025-03-17 Mon |           75 | 2025-02-28 00:00:00
(1 row)
```

Заказы по неделям без пропусков через `generate_series` и `LEFT JOIN`:

```sql
SELECT w.week::date AS week, count(o.id) AS orders
FROM generate_series(date '2025-01-06', date '2025-01-27', interval '1 week') AS w(week)
LEFT JOIN orders o ON o.created_at >= w.week AND o.created_at < w.week + interval '1 week'
GROUP BY w.week
ORDER BY w.week;
```

Результат:

```text
    week    | orders
------------+--------
 2025-01-06 |   6357
 2025-01-13 |   6275
 2025-01-20 |   6362
 2025-01-27 |   6412
(4 rows)
```

Строки:

```sql
SELECT 'Hello' || NULL           AS concat_op,
       concat('Hello', NULL, '!') AS concat_fn,
       concat_ws('-', 'a', NULL, 'c') AS ws,
       upper('abc'), length('привет'), octet_length('привет'),
       substr('PostgreSQL', 5, 3)  AS part,
       split_part('a,b,c', ',', 2) AS second,
       regexp_replace('a1b22c', '[0-9]+', '#', 'g') AS rx;
```

Результат:

```text
 concat_op | concat_fn | ws  | upper | length | octet_length | part | second |  rx
-----------+-----------+-----+-------+--------+--------------+------+--------+-------
           | Hello!    | a-c | ABC   |      6 |           12 | gre  | b      | a#b#c
(1 row)
```

`jsonb`: достаём значения и фильтруем по содержимому.

```sql
SELECT id, attrs->>'color' AS color, (attrs->>'weight_g')::int AS weight_g, attrs->'tags' AS tags_json
FROM products
WHERE attrs @> '{"color": "red", "tags": "sale"}'
ORDER BY id
LIMIT 3;
```

Результат:

```text
 id | color | weight_g | tags_json
----+-------+----------+-----------
  3 | red   |     4334 | "sale"
  8 | red   |     4477 | "sale"
 31 | red   |     2365 | "sale"
(3 rows)
```

Агрегация по значению из `jsonb` и сборка JSON:

```sql
SELECT attrs->>'color' AS color, count(*) AS products
FROM products
GROUP BY 1
ORDER BY products DESC, color;
```

Результат:

```text
 color | products
-------+----------
 white |     2034
 red   |     2033
 green |     2021
 blue  |     1960
 black |     1952
(5 rows)
```

```sql
SELECT jsonb_build_object('id', id, 'name', name, 'price', price) AS doc
FROM products ORDER BY id LIMIT 2;
```

Результат:

```text
                       doc
-------------------------------------------------
 {"id": 1, "name": "Product 1", "price": 485.00}
 {"id": 2, "name": "Product 2", "price": 293.70}
(2 rows)
```

## Упражнения

### 1. Заказы по дням недели
Сколько заказов в 2025 году создано в каждый день недели? Выведи номер (0 = воскресенье), короткое имя дня и количество. Порядок: по номеру.

<details><summary>Решение</summary>

```sql
SELECT extract(dow FROM created_at)::int AS dow,
       to_char(created_at, 'Dy')          AS day_name,
       count(*)                           AS orders
FROM orders
WHERE created_at >= '2025-01-01' AND created_at < '2026-01-01'
GROUP BY 1, 2
ORDER BY 1;
```

Результат:

```text
 dow | day_name | orders
-----+----------+--------
   0 | Sun      |  47762
   1 | Mon      |  47549
   2 | Tue      |  47602
   3 | Wed      |  47753
   4 | Thu      |  47428
   5 | Fri      |  47243
   6 | Sat      |  47606
(7 rows)
```

`to_char` зависит от `lc_time` сеанса; для стабильного имени дня в коде храни справочник.
</details>

### 2. Время жизни клиента
Для клиентов 1–3 выведи `created_at::date`, число полных дней от регистрации до `2026-01-01` и сколько полных лет (через `age`).

<details><summary>Решение</summary>

```sql
SELECT id,
       created_at::date                                  AS registered,
       date '2026-01-01' - created_at::date              AS days,
       extract(year FROM age(date '2026-01-01', created_at::date))::int AS full_years
FROM customers
WHERE id <= 3
ORDER BY id;
```

Результат:

```text
 id | registered | days | full_years
----+------------+------+------------
  1 | 2022-03-06 | 1397 |          3
  2 | 2023-01-25 | 1072 |          2
  3 | 2024-08-27 |  492 |          1
(3 rows)
```

Вычитание двух `date` даёт целое число дней, а `age` — `interval` «лет-месяцев-дней», из которого `extract` достаёт годы.
</details>

### 3. Нормализация почты
Выведи для клиентов 1–3 почту в верхнем регистре, домен (часть после `@`) и локальную часть. Затем найди, сколько клиентов имеет в локальной части **ровно** четырёхзначное число (регулярное выражение).

<details><summary>Решение</summary>

```sql
SELECT id,
       upper(email)               AS upper_email,
       split_part(email, '@', 2)  AS domain,
       split_part(email, '@', 1)  AS local_part
FROM customers WHERE id <= 3 ORDER BY id;
```

Результат:

```text
 id |    upper_email    |   domain    | local_part
----+-------------------+-------------+------------
  1 | USER1@EXAMPLE.COM | example.com | user1
  2 | USER2@EXAMPLE.COM | example.com | user2
  3 | USER3@EXAMPLE.COM | example.com | user3
(3 rows)
```

```sql
SELECT count(*) AS four_digit_users
FROM customers
WHERE email ~ '^user[0-9]{4}@';
```

Результат:

```text
 four_digit_users
------------------
             9000
(1 row)
```

Якоря `^` (начало) и закрывающий `@` исключают `user12345@` и `user123@`: именно четыре цифры. Идентификаторы 1000–9999: ровно 9000 штук.
</details>

### 4. Фильтр по `jsonb`
Сколько активных товаров красного цвета с меткой `sale` и весом больше 5000 г? Выведи также самый тяжёлый такой товар.

<details><summary>Решение</summary>

```sql
SELECT count(*) AS cnt,
       (array_agg(id ORDER BY (attrs->>'weight_g')::int DESC, id))[1] AS heaviest_id,
       max((attrs->>'weight_g')::int) AS heaviest_weight
FROM products
WHERE active
  AND attrs @> '{"color": "red", "tags": "sale"}'
  AND (attrs->>'weight_g')::int > 5000;
```

Результат:

```text
 cnt | heaviest_id | heaviest_weight
-----+-------------+-----------------
   4 |        7252 |            5045
(1 row)
```

`@>` проверяет наличие пар «ключ-значение», а числовое сравнение требует приведения `->>` (текст) к `int`.
</details>

### 5. Календарь без пропусков
Выведи число заказов по месяцам за 2023 год, включая месяцы без заказов (если бы такие были), с помощью `generate_series`.

<details><summary>Решение</summary>

```sql
SELECT m.month::date AS month, count(o.id) AS orders
FROM generate_series(date '2023-01-01', date '2023-12-01', interval '1 month') AS m(month)
LEFT JOIN orders o ON o.created_at >= m.month AND o.created_at < m.month + interval '1 month'
GROUP BY m.month
ORDER BY m.month;
```

Результат:

```text
   month    | orders
------------+--------
 2023-01-01 |  28289
 2023-02-01 |  25614
 2023-03-01 |  28453
 2023-04-01 |  27811
 2023-05-01 |  28118
 2023-06-01 |  27328
 2023-07-01 |  28199
 2023-08-01 |  28112
 2023-09-01 |  27319
 2023-10-01 |  28274
 2023-11-01 |  27386
 2023-12-01 |  28316
(12 rows)
```

Без `generate_series` пустые месяцы просто не появились бы в результате `GROUP BY`. Идея «справочник периодов + `LEFT JOIN`» применяется к отчётам с нулями.
</details>

### 6. Раскрытие массива
Для заказа 1 выведи все его позиции (`order_items`) как одну строку JSON: `{"order_id": ..., "items": [{"product_id": ..., "qty": ...}, ...]}`.

<details><summary>Решение</summary>

```sql
SELECT jsonb_build_object(
         'order_id', order_id,
         'items', jsonb_agg(jsonb_build_object('product_id', product_id, 'qty', quantity) ORDER BY id)
       ) AS doc
FROM order_items
WHERE order_id = 1
GROUP BY order_id;
```

Результат:

```text
                                           doc
------------------------------------------------------------------------------------------
 {"items": [{"qty": 4, "product_id": 748}, {"qty": 4, "product_id": 158}], "order_id": 1}
(1 row)
```

`jsonb_agg` собирает массив из группы, `jsonb_build_object` — объекты; такой запрос заменяет сборку DTO в приложении (но ответ может стать тяжёлым).
</details>
