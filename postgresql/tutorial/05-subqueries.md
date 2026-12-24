# Урок 5. Подзапросы, `EXISTS` и операции над множествами

Время: ~50 минут. Схема и запуск: [README](../README.md).

## C# → SQL

| LINQ | SQL |
|---|---|
| `.Where(c => orders.Any(o => o.CustomerId == c.Id))` | `WHERE EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id)` |
| `.Where(c => !orders.Any(...))` | `WHERE NOT EXISTS (...)` |
| `.Where(x => ids.Contains(x.Id))` | `WHERE id IN (SELECT ...)` |
| `.Where(x => x.Price > list.Average())` | `WHERE price > (SELECT avg(price) FROM ...)` |
| `.Select(c => new { c, Last = c.Orders.Max(o => o.Date) })` | скалярный подзапрос в `SELECT` или `LATERAL` |
| `a.Union(b)`, `a.Concat(b)` | `UNION`, `UNION ALL` |
| `a.Intersect(b)`, `a.Except(b)` | `INTERSECT`, `EXCEPT` |
| `.GroupBy(...).Select(g => g.OrderByDescending(...).First())` | `DISTINCT ON`, оконные функции, `LATERAL` |

## Главное

**Виды подзапросов:**
* **скалярный** — один столбец и не больше одной строки, используется как значение: `price > (SELECT avg(price) FROM products)`. Больше одной строки — ошибка;
* **списковый** — `x IN (SELECT ...)`;
* **коррелированный** — ссылается на внешнюю строку (`WHERE o.customer_id = c.id`), логически выполняется для каждой внешней строки (планировщик обычно превращает в соединение);
* **производная таблица** — в `FROM (SELECT ...) AS t` (псевдоним обязателен).

**`EXISTS` против `IN` против `JOIN`.** `EXISTS` проверяет наличие и останавливается на первой найденной строке; не размножает строки и не зависит от `NULL`. `JOIN` размножает при кратности «один-ко-многим» (потребуется `DISTINCT`). Для «есть/нет связанных» бери `EXISTS`/`NOT EXISTS`.

**`NOT IN` и `NULL`.** `x NOT IN (1, 2, NULL)` никогда не бывает истинным: сравнение с `NULL` даёт «неизвестно». Если подзапрос может вернуть `NULL`, `NOT IN` вернёт 0 строк. Используй `NOT EXISTS`.

**`LATERAL`** — подзапрос в `FROM`, который видит предыдущие таблицы: идеален для «первые N записей на каждую»: `CROSS JOIN LATERAL (SELECT ... WHERE o.customer_id = c.id ORDER BY ... LIMIT 3) t`.

**Операции над множествами:** столбцов должно быть поровну, типы совместимы. `UNION` убирает дубликаты (дорого: сортировка/хеш), `UNION ALL` — нет; почти всегда нужен `UNION ALL`. `INTERSECT`, `EXCEPT` тоже убирают дубликаты. `ORDER BY` — один, в самом конце, по именам первой части.

**`DISTINCT ON (x)`** — расширение PostgreSQL: первая строка каждой группы по `ORDER BY` (`ORDER BY x, дата DESC` — последняя запись на `x`).

## Примеры

Клиенты, у которых есть хотя бы один заказ `cancelled` (первые 3):

```sql
SELECT c.id
FROM customers c
WHERE EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id AND o.status = 'cancelled')
ORDER BY c.id
LIMIT 3;
```

Результат:

```text
 id
----
  1
  2
  3
(3 rows)
```

Скалярный подзапрос: товары дороже средней цены.

```sql
SELECT count(*) AS above_avg
FROM products
WHERE price > (SELECT avg(price) FROM products);
```

Результат:

```text
 above_avg
-----------
      3684
(1 row)
```

Ловушка `NOT IN` с `NULL`:

```sql
SELECT count(*) FILTER (WHERE x NOT IN (SELECT y FROM (VALUES (1), (NULL)) v(y))) AS not_in_with_null,
       count(*) FILTER (WHERE NOT EXISTS (SELECT 1 FROM (VALUES (1), (NULL)) v(y) WHERE v.y = x)) AS not_exists
FROM generate_series(1, 5) AS g(x);
```

Результат:

```text
 not_in_with_null | not_exists
------------------+------------
                0 |          4
(1 row)
```

`UNION` против `UNION ALL` (дубликаты):

```sql
SELECT count(*) AS union_all FROM (SELECT status FROM orders WHERE id <= 10 UNION ALL SELECT status FROM orders WHERE id <= 10) t;
```

Результат:

```text
 union_all
-----------
        20
(1 row)
```

```sql
SELECT count(*) AS union_distinct FROM (SELECT status FROM orders WHERE id <= 10 UNION SELECT status FROM orders WHERE id <= 10) t;
```

Результат:

```text
 union_distinct
----------------
              2
(1 row)
```

`LATERAL`: последние 2 заказа для каждого из первых 3 клиентов:

```sql
SELECT c.id AS customer, t.id AS order_id, t.created_at::date
FROM customers c
CROSS JOIN LATERAL (
    SELECT o.id, o.created_at FROM orders o
    WHERE o.customer_id = c.id
    ORDER BY o.created_at DESC, o.id DESC
    LIMIT 2
) t
WHERE c.id <= 3
ORDER BY c.id, t.created_at DESC;
```

Результат:

```text
 customer | order_id | created_at
----------+----------+------------
        1 |   606226 | 2025-12-30
        1 |   902994 | 2025-12-30
        2 |   765891 | 2025-12-30
        2 |   428697 | 2025-12-30
        3 |   287308 | 2025-12-30
        3 |   135825 | 2025-12-29
(6 rows)
```

`DISTINCT ON`: последний заказ каждого клиента:

```sql
SELECT DISTINCT ON (customer_id) customer_id, id AS last_order, created_at::date
FROM orders
WHERE customer_id <= 3
ORDER BY customer_id, created_at DESC, id DESC;
```

Результат:

```text
 customer_id | last_order | created_at
-------------+------------+------------
           1 |     903053 | 2025-12-30
           2 |     765891 | 2025-12-30
           3 |     287308 | 2025-12-30
(3 rows)
```

## Упражнения

### 1. Клиенты с оплатой
Сколько клиентов имеют хотя бы один заказ, по которому есть успешный платёж (`payments.status = 'ok'`)? Решай через `EXISTS` с двумя уровнями вложенности.

<details><summary>Решение</summary>

```sql
SELECT count(*) AS customers_with_ok_payment
FROM customers c
WHERE EXISTS (
    SELECT 1 FROM orders o
    WHERE o.customer_id = c.id
      AND EXISTS (SELECT 1 FROM payments p WHERE p.order_id = o.id AND p.status = 'ok')
);
```

Результат:

```text
 customers_with_ok_payment
---------------------------
                     98099
(1 row)
```
</details>

### 2. Заказы без платежа
Сколько заказов не имеют ни одной записи в `payments`? Реши через `NOT EXISTS` и убедись, что `LEFT JOIN ... IS NULL` даёт тот же ответ.

<details><summary>Решение</summary>

```sql
SELECT (SELECT count(*) FROM orders o WHERE NOT EXISTS (SELECT 1 FROM payments p WHERE p.order_id = o.id)) AS not_exists,
       (SELECT count(*) FROM orders o LEFT JOIN payments p ON p.order_id = o.id WHERE p.id IS NULL)       AS left_join;
```

Результат:

```text
 not_exists | left_join
------------+-----------
     142675 |    142675
(1 row)
```
</details>

### 3. Выше среднего в своём отделе
Выведи сотрудников, чья зарплата выше средней по их отделу: число таких сотрудников и 3 первых (по `id`) с зарплатой и средней по отделу. Используй коррелированный подзапрос.

<details><summary>Решение</summary>

```sql
SELECT e.id, e.department, e.salary,
       (SELECT round(avg(salary), 2) FROM employees x WHERE x.department = e.department) AS dept_avg
FROM employees e
WHERE e.salary > (SELECT avg(salary) FROM employees x WHERE x.department = e.department)
ORDER BY e.id
LIMIT 3;
```

Результат:

```text
 id | department |  salary   | dept_avg
----+------------+-----------+----------
  1 | Sales      |  99473.63 | 84325.23
  4 | Support    | 115449.06 | 92805.17
  8 | Finance    | 104527.28 | 97418.55
(3 rows)
```

```sql
SELECT count(*) AS above_dept_avg
FROM employees e
WHERE e.salary > (SELECT avg(salary) FROM employees x WHERE x.department = e.department);
```

Результат:

```text
 above_dept_avg
----------------
            155
(1 row)
```

То же без коррелированного подзапроса — оконной функцией (урок 6): `avg(salary) OVER (PARTITION BY department)`.
</details>

### 4. Последние три заказа каждого VIP
Для 3 VIP-клиентов с наименьшими `id` выведи их три последних заказа (`id`, дата). Используй `LATERAL`.

<details><summary>Решение</summary>

```sql
SELECT v.id AS vip, t.id AS order_id, t.created_at::date AS created
FROM (SELECT id FROM customers WHERE is_vip ORDER BY id LIMIT 3) v
CROSS JOIN LATERAL (
    SELECT o.id, o.created_at FROM orders o
    WHERE o.customer_id = v.id
    ORDER BY o.created_at DESC, o.id DESC
    LIMIT 3
) t
ORDER BY v.id, t.created_at DESC, t.id DESC;
```

Результат:

```text
 vip | order_id |  created
-----+----------+------------
  16 |   220886 | 2025-12-30
  16 |    30137 | 2025-12-29
  16 |   301903 | 2025-12-26
  50 |   405613 | 2025-12-30
  50 |   344049 | 2025-12-20
  50 |   646237 | 2025-12-19
  77 |   640974 | 2025-12-28
  77 |   591959 | 2025-12-25
  77 |   506603 | 2025-12-19
(9 rows)
```

`LATERAL` позволяет подзапросу в `FROM` ссылаться на `v.id`. Без индекса по `orders(customer_id, created_at)` каждое обращение просматривает таблицу; с индексом — мгновенно (урок 10).
</details>

### 5. Страны с VIP и без
Из таблицы стран выведи коды, где есть VIP-клиенты (A), и коды, где их нет (B); затем множества `INTERSECT`/`EXCEPT` для сравнения с кодами, где есть клиенты старше 2024 года регистрации. Выведи число кодов в каждом множестве.

<details><summary>Решение</summary>

```sql
WITH vip AS (SELECT DISTINCT country_code FROM customers WHERE is_vip),
     recent AS (SELECT DISTINCT country_code FROM customers WHERE created_at >= '2024-01-01')
SELECT (SELECT count(*) FROM vip)                                  AS vip_countries,
       (SELECT count(*) FROM recent)                               AS recent_countries,
       (SELECT count(*) FROM (SELECT * FROM vip INTERSECT SELECT * FROM recent) t) AS both_sets,
       (SELECT count(*) FROM (SELECT * FROM vip EXCEPT SELECT * FROM recent) t)    AS vip_only,
       (SELECT count(*) FROM (SELECT * FROM vip UNION SELECT * FROM recent) t)     AS either;
```

Результат:

```text
 vip_countries | recent_countries | both_sets | vip_only | either
---------------+------------------+-----------+----------+--------
            12 |               12 |        12 |        0 |     12
(1 row)
```

Здесь все 12 стран попадают в оба множества, поэтому `EXCEPT` пуст. Сам приём (`INTERSECT` — общие, `EXCEPT` — только в первом, `UNION` — любые) полезен для сверки двух наборов идентификаторов.
</details>

### 6. Последняя оценка товара
Для товаров с `id` от 1 до 3 выведи самый свежий отзыв: `product_id`, `rating`, дату. Реши через `DISTINCT ON`.

<details><summary>Решение</summary>

```sql
SELECT DISTINCT ON (product_id) product_id, rating, created_at::date AS reviewed
FROM reviews
WHERE product_id BETWEEN 1 AND 3
ORDER BY product_id, created_at DESC, id DESC;
```

Результат:

```text
 product_id | rating |  reviewed
------------+--------+------------
          1 |      4 | 2025-12-30
          2 |      2 | 2025-12-30
          3 |      4 | 2025-12-30
(3 rows)
```

В `ORDER BY` первая колонка — та же, что в `DISTINCT ON`; следующие определяют, какая строка группы считается «первой».
</details>
