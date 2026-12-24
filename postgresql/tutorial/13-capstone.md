# Урок 13. Итоговые задачи: отчёты по магазину

Время: ~60 минут. Схема и запуск: [README](../README.md).

Шесть аналитических задач, собранных из всего курса: соединения, агрегаты, CTE, оконные функции, `LATERAL`, даты, `jsonb`. Решай сам, потом открывай спойлер. Сложность растёт.

Совет: сначала сформулируй результат словами (какие колонки, одна строка на что?), определи «зерно» (grain) итоговой таблицы и только затем пиши запрос. Большинство ошибок в отчётах — неверное зерно и размножение строк при `JOIN`.

### 1. Сводка воронки по году
Для каждого года создания заказов (2023, 2024, 2025) выведи: всего заказов, долю отменённых (%, 1 знак), долю доставленных (%, 1 знак) и среднюю сумму доставленного заказа.

<details><summary>Решение</summary>

```sql
SELECT extract(year FROM created_at)::int AS year,
       count(*)                                                         AS orders,
       round(100.0 * count(*) FILTER (WHERE status = 'cancelled') / count(*), 1) AS cancelled_pct,
       round(100.0 * count(*) FILTER (WHERE status = 'delivered') / count(*), 1) AS delivered_pct,
       round(avg(total_amount) FILTER (WHERE status = 'delivered'), 2)  AS avg_delivered
FROM orders
GROUP BY 1
ORDER BY 1;
```

Результат:

```text
 year | orders | cancelled_pct | delivered_pct | avg_delivered
------+--------+---------------+---------------+---------------
 2023 | 333219 |          12.4 |          50.0 |       1891.59
 2024 | 333838 |          12.5 |          50.0 |       1888.56
 2025 | 332943 |          12.6 |          50.1 |       1887.30
(3 rows)
```

Зерно: одна строка на год. Все метрики считаются за один проход через `FILTER`.
</details>

### 2. Топ-3 товара в каждой из 3 категорий
Для категорий 240, 241, 242 выведи по 3 товара с наибольшей выручкой от позиций заказов (`quantity * unit_price`): категория, `product_id`, выручка, место в категории. Учитывай только заказы `paid`, `shipped`, `delivered`.

<details><summary>Решение</summary>

```sql
WITH revenue AS (
    SELECT p.category_id, p.id AS product_id, sum(oi.quantity * oi.unit_price) AS revenue
    FROM products p
    JOIN order_items oi ON oi.product_id = p.id
    JOIN orders o       ON o.id = oi.order_id
    WHERE p.category_id IN (240, 241, 242)
      AND o.status IN ('paid', 'shipped', 'delivered')
    GROUP BY p.category_id, p.id
), ranked AS (
    SELECT *, row_number() OVER (PARTITION BY category_id ORDER BY revenue DESC, product_id) AS place
    FROM revenue
)
SELECT category_id, product_id, revenue, place
FROM ranked
WHERE place <= 3
ORDER BY category_id, place;
```

Результат:

```text
 category_id | product_id |  revenue   | place
-------------+------------+------------+-------
         240 |        344 | 1194608.00 |     1
         240 |        638 | 1024534.98 |     2
         240 |        224 |  892239.52 |     3
         241 |        202 | 1766604.80 |     1
         241 |       1433 |  706428.18 |     2
         241 |        294 |  679245.24 |     3
         242 |        386 |  886903.77 |     1
         242 |        782 |  800607.18 |     2
         242 |       2046 |  602779.86 |     3
(9 rows)
```

Агрегат по позициям считается до ранжирования; окно ранжирует уже сгруппированные строки.
</details>

### 3. Клиенты «спящие» и «горячие»
Для каждого клиента с заказами определи дату последнего заказа и сегмент: `'hot'` (последний заказ не старше 90 дней до `2025-12-31`) или `'cold'` (старше). Выведи число клиентов в каждом сегменте.

<details><summary>Решение</summary>

```sql
WITH last_order AS (
    SELECT customer_id, max(created_at) AS last_at
    FROM orders
    GROUP BY customer_id
)
SELECT CASE WHEN last_at >= timestamptz '2025-12-31' - interval '90 days' THEN 'hot' ELSE 'cold' END AS segment,
       count(*) AS customers
FROM last_order
GROUP BY 1
ORDER BY 1;
```

Результат:

```text
 segment | customers
---------+-----------
 cold    |     53931
 hot     |     45541
(2 rows)
```

«Сегодня» передаётся константой, а не `now()`: тогда результат воспроизводим.
</details>

### 4. Среднее время от заказа до отправки
Для отправленных заказов (`shipped_at IS NOT NULL`) по каждому месяцу 2025 года выведи среднее время между `created_at` и `shipped_at` в часах (1 знак) и 95-й перцентиль. Только первые 3 месяца.

<details><summary>Решение</summary>

```sql
SELECT date_trunc('month', created_at)::date AS month,
       count(*) AS shipped_orders,
       round(avg(extract(epoch FROM shipped_at - created_at) / 3600)::numeric, 1) AS avg_hours,
       round((percentile_cont(0.95) WITHIN GROUP (ORDER BY extract(epoch FROM shipped_at - created_at) / 3600))::numeric, 1) AS p95_hours
FROM orders
WHERE shipped_at IS NOT NULL
  AND created_at >= '2025-01-01' AND created_at < '2026-01-01'
GROUP BY 1
ORDER BY 1
LIMIT 3;
```

Результат:

```text
   month    | shipped_orders | avg_hours | p95_hours
------------+----------------+-----------+-----------
 2025-01-01 |          17646 |      59.6 |     113.6
 2025-02-01 |          15766 |      60.2 |     114.1
 2025-03-01 |          17915 |      59.8 |     113.8
(3 rows)
```

Разность `timestamptz` — `interval`; `extract(epoch FROM interval)` переводит её в секунды. `percentile_cont ... WITHIN GROUP` — агрегат-перцентиль.
</details>

### 5. Реферальная сеть
Для клиентов с `id` от 1 до 5 выведи сколько клиентов они привели напрямую (`referred_by`), и сколько в цепочке всего (прямые и косвенные).

<details><summary>Решение</summary>

```sql
WITH RECURSIVE tree AS (
    SELECT id AS root, id AS member, 0 AS depth FROM customers WHERE id <= 5
    UNION ALL
    SELECT t.root, c.id, t.depth + 1
    FROM tree t JOIN customers c ON c.referred_by = t.member
)
SELECT root,
       count(*) FILTER (WHERE depth = 1) AS direct,
       count(*) FILTER (WHERE depth >= 1) AS total_chain,
       COALESCE(max(depth), 0)            AS max_depth
FROM tree
GROUP BY root
ORDER BY root;
```

Результат:

```text
 root | direct | total_chain | max_depth
------+--------+-------------+-----------
    1 |      1 |           1 |         1
    2 |      1 |           1 |         1
    3 |      0 |           0 |         0
    4 |      0 |           0 |         0
    5 |      1 |           1 |         1
(5 rows)
```

Якорь — корни (клиенты 1–5), рекурсивная часть добавляет приглашённых. Глубина считается явным счётчиком.
</details>

### 6. Сверка платежей
Для заказов `paid`, `shipped`, `delivered` сверь `total_amount` с суммой успешных платежей (`payments.status = 'ok'`): сколько заказов вообще без успешного платежа, сколько с несовпадающей суммой и сколько совпало. Затем проверь, нет ли заказов с несколькими платежами (любого статуса): сколько их и какое максимальное число платежей на заказ.

<details><summary>Решение</summary>

```sql
WITH paid AS (
    SELECT order_id, sum(amount) AS paid_amount
    FROM payments
    WHERE status = 'ok'
    GROUP BY order_id
)
SELECT count(*) FILTER (WHERE p.order_id IS NULL)                                      AS no_ok_payment,
       count(*) FILTER (WHERE p.order_id IS NOT NULL AND p.paid_amount <> o.total_amount) AS mismatch,
       count(*) FILTER (WHERE p.paid_amount = o.total_amount)                          AS matched
FROM orders o
LEFT JOIN paid p ON p.order_id = o.id
WHERE o.status IN ('paid', 'shipped', 'delivered');
```

Результат:

```text
 no_ok_payment | mismatch | matched
---------------+----------+---------
         36991 |        0 |  712959
(1 row)
```

```sql
SELECT count(*) FILTER (WHERE payments > 1) AS orders_with_many_payments, max(payments) AS max_payments
FROM (SELECT order_id, count(*) AS payments FROM payments GROUP BY order_id) t;
```

Результат:

```text
 orders_with_many_payments | max_payments
---------------------------+--------------
                         0 |            1
(1 row)
```

Платежи агрегируются **до** соединения (одна строка на заказ): в реальной системе у заказа бывает несколько попыток оплаты, и прямое соединение размножило бы заказ и исказило бы суммы. `LEFT JOIN` сохраняет заказы без платежа. В этих данных у каждого заказа не больше одного платежа и расхождений нет: отсутствие находок — тоже результат проверки.
</details>
