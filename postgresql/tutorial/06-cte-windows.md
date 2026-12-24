# Урок 6. `WITH` (CTE) и оконные функции

Время: ~60 минут. Схема и запуск: [README](../README.md). Подробные тренировки: [02-window-functions.md](../exercises/02-window-functions.md), [03-cte-recursion.md](../exercises/03-cte-recursion.md).

## C# → SQL

| C# | SQL |
|---|---|
| локальные переменные, разбивка запроса на шаги | `WITH step1 AS (...), step2 AS (...) SELECT ...` |
| рекурсивный обход дерева | `WITH RECURSIVE` |
| `.GroupBy(k).SelectMany(g => g.OrderBy(x).Select((r, i) => new { r, Rank = i + 1 }))` | `row_number() OVER (PARTITION BY k ORDER BY x)` |
| накопительная сумма (`Aggregate`) | `sum(x) OVER (ORDER BY d)` |
| `list[i - 1]`, `list[i + 1]` | `lag(x)`, `lead(x)` |
| `.Select((x, i) => ...)` | `row_number() OVER (ORDER BY ...)` |

## Главное

**CTE (`WITH`)** — именованный подзапрос, который можно использовать несколько раз в основном запросе; делает длинный запрос читаемым как цепочку шагов. С PostgreSQL 12 неизменяемые CTE по умолчанию «встраиваются» (как подзапрос); `MATERIALIZED` / `NOT MATERIALIZED` управляют этим явно.

**Оконная функция** считает значение для строки **по связанным строкам («окну»), не схлопывая их** — в отличие от `GROUP BY`. Синтаксис: `функция(...) OVER (PARTITION BY группа ORDER BY порядок [рамка])`.
* `PARTITION BY` делит на независимые окна (необязателен);
* `ORDER BY` задаёт порядок внутри окна; для агрегатов с `ORDER BY` по умолчанию рамка — от начала до текущей строки (поэтому `sum(x) OVER (ORDER BY d)` даёт накопительную сумму);
* ранги: `row_number()` (всегда уникален), `rank()` (при равенстве одинаковый ранг с «дыркой»), `dense_rank()` (без дырок);
* смещения: `lag(x, n)`, `lead(x, n)`; границы: `first_value`, `last_value`, `nth_value`; доли: `ntile(n)`, `percent_rank()`;
* агрегаты как оконные: `sum/avg/count/min/max(...) OVER (...)`.

**Оконные функции нельзя использовать в `WHERE`**: они считаются после фильтрации. Чтобы отфильтровать по рангу, оберни запрос в подзапрос/CTE: «топ-N на группу» = `row_number()` во вложенном запросе + `WHERE rn <= N` снаружи.

**Рамка:** `ROWS BETWEEN 6 PRECEDING AND CURRENT ROW` — скользящее окно по строкам; `RANGE` работает со значениями (равные значения одной группы входят вместе). `last_value` без явной рамки возвращает текущую строку — ловушка.

**Рекурсивный CTE:** `WITH RECURSIVE t AS (якорь UNION ALL рекурсивная часть, которая ссылается на t) SELECT ...`. Шаги: выполнить якорь; затем повторять рекурсивную часть над результатом прошлого шага, пока он не станет пустым. Защита от циклов: счётчик глубины или массив пройденных id.

## Примеры

CTE по шагам: сначала выручка по клиентам, затем только лидеры.

```sql
WITH per_customer AS (
    SELECT customer_id, sum(total_amount) AS revenue
    FROM orders
    WHERE status IN ('paid', 'shipped', 'delivered')
    GROUP BY customer_id
)
SELECT customer_id, revenue
FROM per_customer
ORDER BY revenue DESC, customer_id
LIMIT 3;
```

Результат:

```text
 customer_id |   revenue
-------------+-------------
           1 | 14533703.35
           2 |  4511078.16
           3 |  3241700.39
(3 rows)
```

Ранги в отделе (`row_number`, `rank`, `dense_rank` на значениях с повторами):

```sql
SELECT x, row_number() OVER (ORDER BY x) AS rn,
          rank()       OVER (ORDER BY x) AS rnk,
          dense_rank() OVER (ORDER BY x) AS dense
FROM (VALUES (10), (20), (20), (30)) t(x);
```

Результат:

```text
 x  | rn | rnk | dense
----+----+-----+-------
 10 |  1 |   1 |     1
 20 |  2 |   2 |     2
 20 |  3 |   2 |     2
 30 |  4 |   4 |     3
(4 rows)
```

Топ-2 самых дорогих товара в каждой из трёх категорий:

```sql
SELECT category_id, id, price, rn
FROM (
    SELECT category_id, id, price,
           row_number() OVER (PARTITION BY category_id ORDER BY price DESC, id) AS rn
    FROM products
    WHERE category_id IN (240, 241, 242)
) t
WHERE rn <= 2
ORDER BY category_id, rn;
```

Результат:

```text
 category_id |  id  | price  | rn
-------------+------+--------+----
         240 | 9748 | 993.38 |  1
         240 | 3940 | 986.89 |  2
         241 | 4263 | 982.14 |  1
         241 | 3789 | 975.54 |  2
         242 | 9810 | 993.95 |  1
         242 | 2046 | 970.66 |  2
(6 rows)
```

Накопительная сумма и разница с предыдущей строкой:

```sql
SELECT id, created_at::date AS d, total_amount,
       sum(total_amount) OVER (ORDER BY created_at, id) AS running_total,
       total_amount - lag(total_amount) OVER (ORDER BY created_at, id) AS diff_prev
FROM orders
WHERE customer_id = 42
ORDER BY created_at, id
LIMIT 4;
```

Результат:

```text
   id   |     d      | total_amount | running_total | diff_prev
--------+------------+--------------+---------------+-----------
 543040 | 2023-01-03 |      1100.63 |       1100.63 |
 334146 | 2023-01-07 |        15.00 |       1115.63 |  -1085.63
 339511 | 2023-01-07 |       715.52 |       1831.15 |    700.52
 945564 | 2023-01-08 |      2055.79 |       3886.94 |   1340.27
(4 rows)
```

Агрегат как оконная функция: доля заказа в сумме клиента.

```sql
SELECT id, total_amount,
       round(100 * total_amount / sum(total_amount) OVER (PARTITION BY customer_id), 1) AS pct_of_customer
FROM orders
WHERE customer_id = 42
ORDER BY id
LIMIT 3;
```

Результат:

```text
  id  | total_amount | pct_of_customer
------+--------------+-----------------
  304 |      2986.65 |             0.4
  812 |      6836.08 |             0.9
 1032 |       836.96 |             0.1
(3 rows)
```

Рекурсивный CTE: цепочка руководителей сотрудника 10 вверх до корня.

```sql
WITH RECURSIVE chain AS (
    SELECT id, manager_id, full_name, 0 AS depth FROM employees WHERE id = 10
    UNION ALL
    SELECT e.id, e.manager_id, e.full_name, c.depth + 1
    FROM employees e JOIN chain c ON e.id = c.manager_id
)
SELECT depth, id, full_name FROM chain ORDER BY depth;
```

Результат:

```text
 depth | id |  full_name
-------+----+-------------
     0 | 10 | Employee 10
     1 |  3 | Employee 3
     2 |  2 | Employee 2
     3 |  1 | Employee 1
(4 rows)
```

## Упражнения

### 1. Второй по зарплате в отделе
Для каждого отдела выведи сотрудника со второй по величине зарплатой (имя, отдел, зарплата).

<details><summary>Решение</summary>

```sql
SELECT department, full_name, salary
FROM (SELECT department, full_name, salary,
             dense_rank() OVER (PARTITION BY department ORDER BY salary DESC) AS r
      FROM employees) t
WHERE r = 2
ORDER BY department;
```

Результат:

```text
 department  |  full_name   |  salary
-------------+--------------+-----------
 Engineering | Employee 199 | 146034.79
 Finance     | Employee 100 | 146669.54
 HR          | Employee 273 | 132296.58
 Sales       | Employee 22  | 142091.39
 Support     | Employee 51  | 148968.74
(5 rows)
```

Оконная функция вынесена в подзапрос: в `WHERE` её использовать нельзя. При дубликатах зарплат `dense_rank` даёт «вторую по величине» величину, `row_number` — вторую строку.
</details>

### 2. Нарастающий итог по дням
Для оплаченных заказов (`paid`) за январь 2025 посчитай выручку по дням и нарастающий итог. Первые 5 дней.

<details><summary>Решение</summary>

```sql
WITH daily AS (
    SELECT created_at::date AS day, sum(total_amount) AS revenue
    FROM orders
    WHERE status = 'paid' AND created_at >= '2025-01-01' AND created_at < '2025-02-01'
    GROUP BY 1
)
SELECT day, revenue, sum(revenue) OVER (ORDER BY day) AS running
FROM daily
ORDER BY day
LIMIT 5;
```

Результат:

```text
    day     |  revenue  |  running
------------+-----------+------------
 2025-01-01 | 216355.36 |  216355.36
 2025-01-02 | 226150.07 |  442505.43
 2025-01-03 | 211241.91 |  653747.34
 2025-01-04 | 254983.53 |  908730.87
 2025-01-05 | 222224.02 | 1130954.89
(5 rows)
```

Сначала `GROUP BY` в CTE, затем окно над дневными итогами: окно работает после группировки.
</details>

### 3. Рост от месяца к месяцу
Выведи выручку по месяцам 2025 года (заказы `delivered`) и процент роста к предыдущему месяцу.

<details><summary>Решение</summary>

```sql
WITH m AS (
    SELECT date_trunc('month', created_at)::date AS month, sum(total_amount) AS revenue
    FROM orders
    WHERE status = 'delivered' AND created_at >= '2025-01-01' AND created_at < '2026-01-01'
    GROUP BY 1
)
SELECT month, revenue,
       round(100.0 * (revenue - lag(revenue) OVER (ORDER BY month)) / lag(revenue) OVER (ORDER BY month), 1) AS growth_pct
FROM m
ORDER BY month;
```

Результат:

```text
   month    |   revenue   | growth_pct
------------+-------------+------------
 2025-01-01 | 26900099.52 |
 2025-02-01 | 23788906.84 |      -11.6
 2025-03-01 | 26886378.06 |       13.0
 2025-04-01 | 25948095.47 |       -3.5
 2025-05-01 | 26754345.84 |        3.1
 2025-06-01 | 25948811.73 |       -3.0
 2025-07-01 | 26825240.03 |        3.4
 2025-08-01 | 27068661.08 |        0.9
 2025-09-01 | 25911591.91 |       -4.3
 2025-10-01 | 26408803.09 |        1.9
 2025-11-01 | 26298374.03 |       -0.4
 2025-12-01 | 25869738.56 |       -1.6
(12 rows)
```

У первой строки `lag` даёт `NULL`, поэтому и процент `NULL`.
</details>

### 4. Квартили зарплат
Раздели сотрудников отдела `Sales` на 4 группы по зарплате (`ntile`) и выведи для каждой группы число людей, минимум и максимум зарплаты.

<details><summary>Решение</summary>

```sql
SELECT quartile, count(*) AS people, min(salary) AS min_salary, max(salary) AS max_salary
FROM (SELECT salary, ntile(4) OVER (ORDER BY salary) AS quartile
      FROM employees WHERE department = 'Sales') t
GROUP BY quartile
ORDER BY quartile;
```

Результат:

```text
 quartile | people | min_salary | max_salary
----------+--------+------------+------------
        1 |     15 |   32740.59 |   49987.85
        2 |     15 |   50412.01 |   83211.81
        3 |     15 |   86802.34 |  111121.42
        4 |     15 |  111243.98 |  147828.82
(4 rows)
```
</details>

### 5. Скользящее среднее
Для клиента 42 посчитай среднюю сумму его заказов по скользящему окну из текущей и двух предыдущих строк (по дате). Первые 5 строк.

<details><summary>Решение</summary>

```sql
SELECT id, created_at::date AS d, total_amount,
       round(avg(total_amount) OVER (ORDER BY created_at, id ROWS BETWEEN 2 PRECEDING AND CURRENT ROW), 2) AS moving_avg
FROM orders
WHERE customer_id = 42
ORDER BY created_at, id
LIMIT 5;
```

Результат:

```text
   id   |     d      | total_amount | moving_avg
--------+------------+--------------+------------
 543040 | 2023-01-03 |      1100.63 |    1100.63
 334146 | 2023-01-07 |        15.00 |     557.82
 339511 | 2023-01-07 |       715.52 |     610.38
 945564 | 2023-01-08 |      2055.79 |     928.77
 886174 | 2023-01-14 |        26.87 |     932.73
(5 rows)
```

Рамка `ROWS BETWEEN 2 PRECEDING AND CURRENT ROW` — «до трёх строк». У первой строки окно из одной строки, у второй из двух.
</details>

### 6. Рекурсия: подчинённые
Найди всех прямых и косвенных подчинённых сотрудника 2 (без него самого): сколько их и максимальная глубина.

<details><summary>Решение</summary>

```sql
WITH RECURSIVE sub AS (
    SELECT id, 1 AS depth FROM employees WHERE manager_id = 2
    UNION ALL
    SELECT e.id, s.depth + 1 FROM employees e JOIN sub s ON e.manager_id = s.id
)
SELECT count(*) AS subordinates, max(depth) AS max_depth FROM sub;
```

Результат:

```text
 subordinates | max_depth
--------------+-----------
          156 |        10
(1 row)
```

Якорь — прямые подчинённые; рекурсивная часть добавляет следующий уровень до пустого результата. Деревья здесь без циклов; для графов с возможными циклами храни массив пройденных узлов и проверяй `NOT (id = ANY(path))`.
</details>
