# Урок 2. `NULL`, типы и `CASE`

Время: ~40 минут. Схема и запуск: [README](../README.md).

## C# → SQL

| C# | SQL |
|---|---|
| `null`, `int?`, `string?` | `NULL` (в колонке без `NOT NULL`) |
| `x == null`, `x != null` | `x IS NULL`, `x IS NOT NULL` |
| `x ?? y` | `COALESCE(x, y)` |
| `cond ? a : b` | `CASE WHEN cond THEN a ELSE b END` |
| `x == 0 ? null : y / x` | `y / NULLIF(x, 0)` |
| `decimal` | `numeric(p, s)` — точные деньги |
| `double`, `float` | `double precision`, `real` — приблизительные |
| `int`, `long` | `integer`, `bigint` |
| `string` | `text` (то же, что `varchar` без длины) |
| `bool` | `boolean` |
| `DateTime`, `DateTimeOffset` | `timestamp`, `timestamptz` (лучше второй) |
| `Guid` | `uuid` |
| `Dictionary`/JSON | `jsonb` |

## Главное

**`NULL` — это «неизвестно», а не «пусто» и не «0».** Любое сравнение с `NULL` даёт не `true` и не `false`, а `NULL` (трёхзначная логика): `NULL = NULL` — `NULL`, `NULL <> 1` — `NULL`. Строка попадает в результат `WHERE`, только если условие **истинно**; `NULL` отсекается так же, как `false`.

**Следствия:**
* проверка только `IS NULL` / `IS NOT NULL`, а ещё `IS DISTINCT FROM` (сравнение, где `NULL` равен `NULL`);
* `NOT IN (...)` со списком или подзапросом, где есть `NULL`, **не возвращает ничего** (ловушка, урок 5);
* арифметика и склейка с `NULL` дают `NULL`: `price + NULL` → `NULL` (но `concat(a, b)` пропускает `NULL`, а `a || b` — нет);
* агрегаты (`sum`, `avg`, `count(col)`) **пропускают** `NULL`, `count(*)` считает все строки (урок 3);
* при сортировке `NULL` считается больше любого значения: в `ASC` он в конце, в `DESC` в начале; управляй через `NULLS FIRST/LAST`.

**`COALESCE(a, b, c)`** возвращает первое не-`NULL`; **`NULLIF(a, b)`** — `NULL`, если `a = b` (защита от деления на ноль).

**`CASE`** — это выражение (возвращает значение), а не оператор. Ветки проверяются сверху вниз; без `ELSE` результат `NULL`. Две формы: `CASE WHEN cond ...` и `CASE x WHEN 1 THEN ...`.

**Типы.** `numeric(10,2)` — десятичный, без ошибок округления (деньги!). `double precision` — двоичный: `0.1 + 0.2 <> 0.3`. Целочисленное деление **усекает**: `7 / 2 = 3`; для дробного результата приведи тип: `7 / 2.0` или `7::numeric / 2`. `text` и `varchar(n)` по скорости одинаковы; ограничение длины — только если оно бизнес-правило. Во времени предпочитай `timestamptz` (хранит момент; показывает в поясе сеанса).

**Приведение:** `x::int` или `CAST(x AS int)`; ошибка формата — исключение (`invalid input syntax`). Неявное приведение в сравнении колонки с литералом другого типа может отключить индекс (урок 10).

## Примеры

Трёхзначная логика:

```sql
SELECT NULL = NULL        AS eq_null,
       NULL IS NULL       AS is_null,
       1 = ANY(ARRAY[1, NULL])  AS any_found,
       2 = ANY(ARRAY[1, NULL])  AS any_unknown,
       NULL IS DISTINCT FROM 1  AS distinct_from;
```

Результат:

```text
 eq_null | is_null | any_found | any_unknown | distinct_from
---------+---------+-----------+-------------+---------------
         | t       | t         |             | t
(1 row)
```

`orders.shipped_at` заполнена не у всех заказов:

```sql
SELECT count(*)                         AS total,
       count(shipped_at)                AS with_date,
       count(*) - count(shipped_at)     AS without_date,
       count(*) FILTER (WHERE shipped_at IS NULL) AS check_is_null
FROM orders;
```

Результат:

```text
  total  | with_date | without_date | check_is_null
---------+-----------+--------------+---------------
 1000000 |    625158 |       374842 |        374842
(1 row)
```

`WHERE shipped_at = NULL` и `<> NULL` не находят ничего:

```sql
SELECT count(*) FILTER (WHERE shipped_at = NULL) AS eq_null,
       count(*) FILTER (WHERE shipped_at <> NULL) AS ne_null,
       count(*) FILTER (WHERE shipped_at IS NULL) AS is_null
FROM orders;
```

Результат:

```text
 eq_null | ne_null | is_null
---------+---------+---------
       0 |       0 |  374842
(1 row)
```

`COALESCE`, `CASE`, `NULLIF`:

```sql
SELECT id,
       referred_by,
       COALESCE(referred_by::text, 'organic') AS source,
       CASE WHEN is_vip THEN 'VIP' WHEN created_at < '2023-01-01' THEN 'early' ELSE 'regular' END AS segment,
       10 / NULLIF(id - 3, 0) AS safe_div
FROM customers
WHERE id BETWEEN 1 AND 5
ORDER BY id;
```

Результат:

```text
 id | referred_by | source  | segment | safe_div
----+-------------+---------+---------+----------
  1 |             | organic | early   |       -5
  2 |             | organic | regular |      -10
  3 |             | organic | regular |
  4 |             | organic | early   |       10
  5 |             | organic | regular |        5
(5 rows)
```

Целочисленное деление и точность:

```sql
SELECT 7 / 2          AS int_div,
       7 / 2.0        AS dec_div,
       7::numeric / 2 AS cast_div,
       0.1::float8 + 0.2::float8 = 0.3::float8 AS float_eq,
       0.1::numeric + 0.2::numeric = 0.3::numeric AS numeric_eq;
```

Результат:

```text
 int_div |      dec_div       |      cast_div      | float_eq | numeric_eq
---------+--------------------+--------------------+----------+------------
       3 | 3.5000000000000000 | 3.5000000000000000 | f        | t
(1 row)
```

`NULL` в сортировке:

```sql
SELECT id, shipped_at
FROM orders
WHERE status = 'paid'
ORDER BY shipped_at DESC NULLS LAST, id
LIMIT 3;
```

Результат:

```text
 id | shipped_at
----+------------
 15 |
 32 |
 40 |
(3 rows)
```

## Упражнения

### 1. Сколько всех и сколько без реферера
Для клиентов выведи: всего, сколько пришли по рекомендации (`referred_by` не `NULL`), сколько «органически», и долю органических в процентах с одним знаком после запятой.

<details><summary>Решение</summary>

```sql
SELECT count(*)                                              AS total,
       count(referred_by)                                    AS referred,
       count(*) - count(referred_by)                         AS organic,
       round(100.0 * (count(*) - count(referred_by)) / count(*), 1) AS organic_pct
FROM customers;
```

Результат:

```text
 total  | referred | organic | organic_pct
--------+----------+---------+-------------
 100000 |    19651 |   80349 |        80.3
(1 row)
```

`count(referred_by)` пропускает `NULL`. Множитель `100.0` (а не `100`) нужен, чтобы деление было дробным.
</details>

### 2. Сегменты заказов
Для заказов клиента 42 выведи `id`, `total_amount` и колонку `size`: `'big'` при сумме >= 3000, `'medium'` при >= 1000, иначе `'small'`. Отсортируй по `id`.

<details><summary>Решение</summary>

```sql
SELECT id, total_amount,
       CASE WHEN total_amount >= 3000 THEN 'big'
            WHEN total_amount >= 1000 THEN 'medium'
            ELSE 'small' END AS size
FROM orders
WHERE customer_id = 42
ORDER BY id;
```

Результат:

```text
   id   | total_amount |  size
--------+--------------+--------
    304 |      2986.65 | medium
    812 |      6836.08 | big
   1032 |       836.96 | small
   1594 |      2080.72 | medium
   4291 |      1764.41 | medium
   4551 |      1985.54 | medium
   5643 |      1463.44 | medium
   7336 |      1478.84 | medium
   7413 |       337.51 | small
   9457 |      3380.51 | big
  14444 |       599.92 | small
  16609 |       858.82 | small
  18638 |      1581.08 | medium
  24764 |      1088.04 | medium
  25301 |       470.50 | small
  25985 |      3928.22 | big
  28724 |       651.43 | small
  31480 |       398.02 | small
  31614 |       576.50 | small
  37912 |      2804.81 | medium
  40336 |       948.21 | small
  41988 |      3216.18 | big
  44117 |      4628.20 | big
  45752 |      3326.18 | big
  46038 |      1870.74 | medium
...
(429 rows)
```

Ветки идут сверху вниз, срабатывает первая подошедшая: порядок условий важен.
</details>

### 3. Ловушка `<>`
Сколько заказов имеют `status <> 'delivered'`, и сколько из них — если дополнительно считать заказы с `status IS NULL`? Почему результат не изменится, и когда `<>` с `NULL` меняет ответ?

<details><summary>Решение</summary>

```sql
SELECT count(*) FILTER (WHERE status <> 'delivered') AS not_delivered,
       count(*) FILTER (WHERE status IS DISTINCT FROM 'delivered') AS distinct_from
FROM orders;
```

Результат:

```text
 not_delivered | distinct_from
---------------+---------------
        499737 |        499737
(1 row)
```

Колонка `status` объявлена `NOT NULL`, поэтому оба числа совпадают. Для колонки, допускающей `NULL` (например, `shipped_at`), `shipped_at <> '2024-01-01'` **не** вернёт строки с `NULL`, а `IS DISTINCT FROM` вернёт.

```sql
SELECT count(*) FILTER (WHERE shipped_at <> '2024-01-01')               AS plain_ne,
       count(*) FILTER (WHERE shipped_at IS DISTINCT FROM '2024-01-01') AS distinct_from
FROM orders;
```

Результат:

```text
 plain_ne | distinct_from
----------+---------------
   625158 |       1000000
(1 row)
```
</details>

### 4. Безопасное деление
Для первых 5 товаров (по `id`) посчитай цену за килограмм: `price / (weight_g / 1000.0)`, где `weight_g` лежит в `attrs->>'weight_g'`. Если вес равен 0 или не задан, результат должен быть `NULL`, а не ошибка. Приведи типы явно.

<details><summary>Решение</summary>

```sql
SELECT id, price,
       (attrs->>'weight_g')::int AS weight_g,
       round(price / NULLIF((attrs->>'weight_g')::int / 1000.0, 0), 2) AS price_per_kg
FROM products
ORDER BY id
LIMIT 5;
```

Результат:

```text
 id | price  | weight_g | price_per_kg
----+--------+----------+--------------
  1 | 485.00 |      972 |       498.97
  2 | 293.70 |      695 |       422.59
  3 | 499.81 |     4334 |       115.32
  4 | 419.94 |     3524 |       119.17
  5 |  24.98 |     3586 |         6.97
(5 rows)
```

`->>` достаёт значение `jsonb` как текст (урок 7), а текст нужно привести к числу. `NULLIF(x, 0)` превращает нулевой вес в `NULL`, и деление даёт `NULL` вместо ошибки `division by zero`. Для отсутствующего ключа `->>` тоже вернёт `NULL`.
</details>

### 5. Точность денег
Объясни разницу и проверь: сумма `0.1` десять раз как `double precision` и как `numeric`.

<details><summary>Решение</summary>

```sql
SELECT sum(0.1::float8) AS float_sum,
       sum(0.1::numeric) AS numeric_sum,
       sum(0.1::float8) = 1.0 AS float_is_one,
       sum(0.1::numeric) = 1.0 AS numeric_is_one
FROM generate_series(1, 10);
```

Результат:

```text
     float_sum      | numeric_sum | float_is_one | numeric_is_one
--------------------+-------------+--------------+----------------
 0.9999999999999999 |         1.0 | f            | t
(1 row)
```

`double precision` хранит двоичное приближение, ошибки накапливаются; `numeric` — точная десятичная арифметика (медленнее, но для денег обязательна). В C# это `double` против `decimal`.
</details>
