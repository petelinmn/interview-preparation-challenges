# CTE и рекурсия

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

### 1. Клиенты выше среднего по своей стране (цепочка CTE)
Выручка клиента, средняя выручка по стране, число клиентов выше среднего по странам. Реши тремя CTE подряд и сравни с вариантом на оконной функции.

<details><summary>Решение</summary>

```sql
WITH cust AS (
  SELECT customer_id, sum(total_amount) AS s FROM orders GROUP BY 1
), cc AS (
  SELECT c.id, c.country_code, cu.s FROM customers c JOIN cust cu ON cu.customer_id = c.id
), avgc AS (
  SELECT country_code, avg(s) AS a FROM cc GROUP BY 1
)
SELECT cc.country_code, count(*) AS above
FROM cc JOIN avgc USING (country_code)
WHERE cc.s > avgc.a GROUP BY 1 ORDER BY above DESC LIMIT 3;
```
Проверь себя: US 7703, DE 3333, FR 2505. Вариант с окном: `avg(s) OVER (PARTITION BY country_code)` в `cc`, тогда CTE `avgc` не нужен.
</details>

### 2. Календарь без дыр (рекурсивный CTE + окно)
Выручка клиента 42 (без `cancelled`) за каждый день декабря 2025, включая дни без заказов (0), и нарастающий итог. Календарь построй рекурсивным CTE.

<details><summary>Решение</summary>

```sql
WITH RECURSIVE days AS (
  SELECT date '2025-12-01' AS d
  UNION ALL
  SELECT d + 1 FROM days WHERE d < date '2025-12-31'
), rev AS (
  SELECT created_at::date AS d, sum(total_amount) AS r
  FROM orders WHERE customer_id = 42 AND status <> 'cancelled' GROUP BY 1
)
SELECT days.d, coalesce(rev.r, 0) AS r,
       sum(coalesce(rev.r, 0)) OVER (ORDER BY days.d) AS running
FROM days LEFT JOIN rev USING (d) ORDER BY d;
```
Проверь себя: 2025-12-01 — 2628.82, 12-02 — 7400.11 (итог 10028.93), 12-03 — 0 (итог тот же). Для такого календаря проще `generate_series`, но рекурсивная форма показывает механику.
</details>

## Рекурсивные CTE

### 3. Путь категории и число товаров в корневой ветке
а) Для каждой категории построй путь `Root 1 > Sub 1 > Leaf 1` и глубину.
б) Сколько товаров в каждой корневой категории (включая все уровни ниже)?

<details><summary>Решение</summary>

```sql
-- а) путь накапливается в рекурсивной части
WITH RECURSIVE t AS (
  SELECT id, name::text AS path, 0 AS depth FROM categories WHERE parent_id IS NULL
  UNION ALL
  SELECT c.id, t.path || ' > ' || c.name, t.depth + 1
  FROM categories c JOIN t ON c.parent_id = t.id
)
SELECT id, path, depth FROM t WHERE id IN (1, 101, 201) ORDER BY id;

-- б) каждому узлу запоминаем корень, от которого начали
WITH RECURSIVE t AS (
  SELECT id AS root, id FROM categories WHERE parent_id IS NULL
  UNION ALL
  SELECT t.root, c.id FROM categories c JOIN t ON c.parent_id = t.id
)
SELECT t.root, count(p.id) AS products
FROM t LEFT JOIN products p ON p.category_id = t.id
GROUP BY 1 ORDER BY 1;
```
Проверь себя: а) `Root 1`, `Root 1 > Sub 1`, `Root 1 > Sub 1 > Leaf 1`, глубины 0, 1, 2; б) корень 1 — 1308 товаров, 2 — 1231, 3 — 1246. `name::text` в якоре обязателен: у `name` тип `text`, но тип колонки рекурсивной части должен совпасть с типом якоря точно.
</details>

### 4. Цепочка руководителей
Для сотрудника 300 выведи цепочку руководителей до директора (у директора `manager_id IS NULL`) с уровнем.

<details><summary>Решение</summary>

```sql
WITH RECURSIVE ch AS (
  SELECT id, manager_id, full_name, 0 AS lvl FROM employees WHERE id = 300
  UNION ALL
  SELECT e.id, e.manager_id, e.full_name, ch.lvl + 1
  FROM employees e JOIN ch ON e.id = ch.manager_id
)
SELECT * FROM ch ORDER BY lvl;
```
Проверь себя: 300 → 278 → 97 → 12 → 1 (5 строк, `lvl` 0–4). Здесь рекурсия идёт вверх: соединяем по `e.id = ch.manager_id`.
</details>

### 5. Подчинённые всех уровней и фонд зарплат
Для каждого сотрудника: сколько у него подчинённых на всех уровнях и сумма зарплат всей его ветки (вместе с ним). Топ-4 по числу подчинённых.

<details><summary>Решение</summary>

```sql
WITH RECURSIVE sub AS (
  SELECT id AS mgr, id AS emp FROM employees
  UNION ALL
  SELECT sub.mgr, e.id FROM employees e JOIN sub ON e.manager_id = sub.emp
)
SELECT mgr, count(*) - 1 AS reports, round(sum(e.salary)) AS payroll
FROM sub JOIN employees e ON e.id = sub.emp
GROUP BY mgr ORDER BY reports DESC LIMIT 4;
```
Проверь себя: 1 — 299 подчинённых (все, кроме него), 12 — 105, 4 — 78, 2 — 75. Фонд зарплат директора 26 713 610 (зарплаты в данных случайные, но фиксированные `setseed`). Из `count(*)` вычитаем 1: сам менеджер входит в свою ветку.
</details>

### 6. Глубина цепочек рефералов
`customers.referred_by` — кто пригласил клиента. Корень — клиент без пригласившего (глубина 1). Сколько клиентов на каждой глубине?

<details><summary>Решение</summary>

```sql
WITH RECURSIVE r AS (
  SELECT id, 1 AS depth FROM customers WHERE referred_by IS NULL
  UNION ALL
  SELECT c.id, r.depth + 1 FROM customers c JOIN r ON c.referred_by = r.id
)
SELECT depth, count(*) FROM r GROUP BY 1 ORDER BY 1;
```
Проверь себя: глубина 1 — 80349, 2 — 15883, 3 — 3072, 4 — 577, 5 — 103, 6 — 14, 7 — 1, 8 — 1 (сумма 100 000). Цикла в данных нет, потому что `referred_by` всегда указывает на меньший `id`. Если циклы возможны, добавь в рекурсию массив пройденных id и условие `NOT c.id = ANY(path)` или используй `CYCLE` (PostgreSQL 14+).
</details>

### 7. Выручка сети рефералов
Для клиента 766 найди всю сеть приглашённых (он сам и его потомки на любой глубине): число клиентов, число заказов и суммарную выручку.

<details><summary>Решение</summary>

```sql
WITH RECURSIVE net AS (
  SELECT id FROM customers WHERE id = 766
  UNION ALL
  SELECT c.id FROM customers c JOIN net ON c.referred_by = net.id
)
SELECT (SELECT count(*) FROM net) AS members,
       count(*) AS orders,
       round(sum(o.total_amount)) AS revenue
FROM orders o WHERE o.customer_id IN (SELECT id FROM net);
```
Проверь себя: 10 клиентов, 234 заказа, 489 440. Не соединяй `net` с `orders` через `LEFT JOIN` и `count(*)` для числа клиентов: клиент с 50 заказами посчитается 50 раз. Поэтому число клиентов вынесено в подзапрос.
</details>

### 8. Числа Фибоначчи (механика рекурсии)
Выведи первые 10 чисел Фибоначчи одной строкой через запятую. Рекурсивная часть может нести несколько колонок.

<details><summary>Решение</summary>

```sql
WITH RECURSIVE fib(n, a, b) AS (
  SELECT 1, 0::bigint, 1::bigint
  UNION ALL
  SELECT n + 1, b, a + b FROM fib WHERE n < 10
)
SELECT string_agg(a::text, ',' ORDER BY n) FROM fib;
```
Проверь себя: `0,1,1,2,3,5,8,13,21,34`. Условие остановки в `WHERE` рекурсивной части обязательно: без него запрос не закончится. Типы в якоре (`0::bigint`) задают тип колонок на все итерации.
</details>
