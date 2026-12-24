# Классика собеседований

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

Задачи, которые интервьюеры задают чаще всего, перенесённые на базу `shop`. Часовой пояс сеанса `UTC`: от него зависят приведения `created_at::date`.

### 1. Вторая по величине зарплата в отделе
Выведи для каждого отдела вторую по величине зарплату. Что изменится, если в отделе две одинаковые максимальные зарплаты?

<details><summary>Решение</summary>

```sql
SELECT department, salary
FROM (SELECT department, salary,
             dense_rank() OVER (PARTITION BY department ORDER BY salary DESC) AS r
      FROM employees) t
WHERE r = 2
ORDER BY department;
```
Проверь себя: Engineering — 146034.79, Finance — 146669.54, HR — 132296.58, Sales — 142091.39, Support — 148968.74. Здесь все 300 зарплат различны, поэтому `row_number`, `rank` и `dense_rank` дали бы тот же ответ. Они расходятся при дубликатах: при двух одинаковых максимумах `rank` вообще не выдаст ранг 2 (после двух единиц идёт 3), а `dense_rank` вернёт следующую по величине зарплату. «Вторая по величине» почти всегда значит `dense_rank`.
</details>

### 2. Дубликаты: найти и удалить
В временной таблице `sub` лежат 1250 строк: 1000 клиентов с `id` 1–1000, плюс копии первых 200 клиентов с `id + 100000` и первых 50 с `id + 200000`. Найди адреса `email`, которые встречаются больше одного раза, и удали дубликаты, оставив строку с наименьшим `id`.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE sub AS SELECT id, email FROM customers WHERE id <= 1000;
INSERT INTO sub SELECT 100000 + id, email FROM customers WHERE id <= 200;   -- INSERT 0 200
INSERT INTO sub SELECT 200000 + id, email FROM customers WHERE id <= 50;    -- INSERT 0 50

SELECT email, count(*) FROM sub GROUP BY email HAVING count(*) > 1;         -- 200 адресов

DELETE FROM sub
WHERE id IN (SELECT id
             FROM (SELECT id, row_number() OVER (PARTITION BY email ORDER BY id) AS rn FROM sub) t
             WHERE rn > 1);                                                 -- DELETE 250
ROLLBACK;
```
Проверь себя: до удаления 1250 строк и 1000 различных адресов, дубликатов 200 групп (у `user10@example.com` три строки); `DELETE 250`; после него 1000 строк, `min(id) = 1`, `max(id) = 1000`. Для таблицы без `id` вместо него используют системный `ctid`. Чтобы дубликатов не появлялось, добавь `UNIQUE (email)`.
</details>

### 3. Медиана суммы заказа
Найди медиану и среднее `total_amount`. Почему они сильно различаются и какую функцию брать для медианы?

<details><summary>Решение</summary>

```sql
SELECT percentile_cont(0.5) WITHIN GROUP (ORDER BY total_amount) AS median,
       avg(total_amount)::numeric(12,2)                          AS mean
FROM orders;
```
Проверь себя: медиана 1483.70, среднее 1888.18. Распределение цен скошено вправо (цена строится как `random()^3`), длинный хвост дорогих заказов тянет среднее вверх. `percentile_cont` интерполирует между двумя серединными значениями, `percentile_disc` берёт реальное значение из набора (на этих данных обе дали 1483.70). Это агрегат с `WITHIN GROUP`, поэтому группируется как обычный: `GROUP BY status`.
</details>

### 4. Воронка по статусам
Для всех заказов посчитай, сколько дошло до оплаты (`status <> 'new'`), до отправки (`shipped` или `delivered`) и до доставки (`delivered`), и доли от общего числа.

<details><summary>Решение</summary>

```sql
SELECT count(*)                                              AS placed,
       count(*) FILTER (WHERE status <> 'new')               AS paid_plus,
       count(*) FILTER (WHERE status IN ('shipped','delivered')) AS shipped_plus,
       count(*) FILTER (WHERE status = 'delivered')          AS delivered,
       round(100.0 * count(*) FILTER (WHERE status <> 'new') / count(*), 1) AS paid_pct,
       round(100.0 * count(*) FILTER (WHERE status IN ('shipped','delivered')) / count(*), 1) AS shipped_pct
FROM orders;
```
Проверь себя: 1000000 → 874891 (87.5%) → 625158 (62.5%) → 500263 (50.0%). Статусы здесь трактуются как стадии, `cancelled` попадает в «оплаченные» вместе с `paid`; в реальной воронке отмену обрабатывают отдельно. Один проход с `FILTER` дешевле четырёх подзапросов.
</details>

### 5. Когортное удержание
Клиенты, зарегистрированные в марте 2023 (`customers.created_at`). Сколько из них сделали хотя бы один заказ в месяц регистрации (месяц 0), в следующем (1) и так до шестого?

<details><summary>Решение</summary>

```sql
WITH cohort AS (
    SELECT id FROM customers
    WHERE created_at >= '2023-03-01' AND created_at < '2023-04-01'
), activity AS (
    SELECT DISTINCT o.customer_id,
           ((extract(year FROM o.created_at) - 2023) * 12
            + extract(month FROM o.created_at) - 3)::int AS k
    FROM orders o JOIN cohort c ON c.id = o.customer_id
)
SELECT k, count(*) AS active
FROM activity WHERE k BETWEEN 0 AND 6
GROUP BY k ORDER BY k;
```
Проверь себя: в когорте 3084 клиента; активных по месяцам 0–6: 679, 670, 630, 646, 698, 657, 653. Удержание здесь ровное, потому что заказы генерируются независимо от даты регистрации (заказы бывают и до регистрации, `k` может быть отрицательным; их отсекает `BETWEEN`). `DISTINCT` нужен, чтобы клиент считался один раз за месяц.
</details>

### 6. Что покупают вместе
Для заказов с `id` до 200000 найди тройку самых частых пар товаров в одном заказе (`p1 < p2`).

<details><summary>Решение</summary>

```sql
SELECT a.product_id AS p1, b.product_id AS p2, count(*) AS n
FROM order_items a
JOIN order_items b ON b.order_id = a.order_id AND a.product_id < b.product_id
WHERE a.order_id <= 200000
GROUP BY 1, 2
ORDER BY n DESC, p1, p2
LIMIT 3;
```
Проверь себя: (1, 2) — 63 заказа, (1, 3) — 54, (1, 5) — 39. Условие `a.product_id < b.product_id` убирает пары с самим собой и зеркальные дубли (1,2) и (2,1). Первые товары популярнее остальных из-за перекоса `power(random(), 2)`. Без ограничения по `order_id` самосоединение 3 млн строк выдаёт миллионы пар: на реальных данных пары считают оффлайн.
</details>

### 7. Рост выручки месяц к месяцу
Выручка (`total_amount`) по месяцам 2024 года и изменение в процентах к предыдущему месяцу. Для первого месяца результат должен быть `NULL`.

<details><summary>Решение</summary>

```sql
SELECT m, rev,
       round(100.0 * (rev - lag(rev) OVER (ORDER BY m)) / lag(rev) OVER (ORDER BY m), 1) AS pct
FROM (SELECT date_trunc('month', created_at)::date AS m, sum(total_amount) AS rev
      FROM orders
      WHERE created_at >= '2024-01-01' AND created_at < '2025-01-01'
      GROUP BY 1) t
ORDER BY m;
```
Проверь себя (первые четыре месяца): 2024-01 — 53471724.40, `NULL`; 2024-02 — 50281790.31, −6.0; 2024-03 — 53593553.22, +6.6; 2024-04 — 51291796.95, −4.3. Окно считается поверх агрегата: сначала `GROUP BY`, потом оконная функция. Деление на `lag` при его `NULL` даёт `NULL`, а при нулевой выручке получилась бы ошибка деления: защищайся `nullif(lag(...), 0)`.
</details>

### 8. Первый заказ дороже 2000
Сколько клиентов потратили на самый первый заказ (по `created_at`, при равенстве по `id`) больше 2000?

<details><summary>Решение</summary>

```sql
SELECT count(*)
FROM (SELECT DISTINCT ON (customer_id) customer_id, total_amount
      FROM orders
      ORDER BY customer_id, created_at, id) t
WHERE total_amount > 2000;
```
Проверь себя: 39016. Всего клиентов с заказами 99472, без заказов 528 (`NOT EXISTS` над `customers`). Тот же результат даёт `row_number() = 1` в подзапросе. `DISTINCT ON` короче, но работает только в PostgreSQL.
</details>

### 9. Несколько заказов в один день
Сколько клиентов хотя бы раз оформляли два и более заказа в один календарный день? Назови клиента с рекордным числом заказов за день.

<details><summary>Решение</summary>

```sql
SELECT count(DISTINCT customer_id)
FROM (SELECT customer_id, created_at::date AS d
      FROM orders GROUP BY 1, 2 HAVING count(*) >= 2) t;

SELECT customer_id, created_at::date AS d, count(*)
FROM orders GROUP BY 1, 2 ORDER BY 3 DESC, 1, 2 LIMIT 1;
```
Проверь себя: 5522 клиента; рекорд у клиента 1: 24 заказа 2025-03-19 (на втором месте он же: 20 заказов 2023-10-18 и 2023-11-27). Клиент 1 самый «тяжёлый» из-за перекоса `power(random(), 2.5)`. Приведение `created_at::date` зависит от часового пояса сеанса.
</details>

### 10. Сотрудники с зарплатой выше начальника
Сколько сотрудников зарабатывают больше своего непосредственного руководителя? Покажи трёх с наибольшим разрывом.

<details><summary>Решение</summary>

```sql
SELECT count(*)
FROM employees e JOIN employees m ON m.id = e.manager_id
WHERE e.salary > m.salary;

SELECT e.id, e.salary, m.id AS manager_id, m.salary AS manager_salary
FROM employees e JOIN employees m ON m.id = e.manager_id
WHERE e.salary > m.salary
ORDER BY e.salary - m.salary DESC, e.id
LIMIT 3;
```
Проверь себя: 161. Топ-3: сотрудник 173 (146364.31) при начальнике 24 (33102.80), 155 (130025.70) при начальнике 88 (31686.77), 120 (145333.19) при начальнике 80 (47681.29). У CEO (`manager_id IS NULL`) нет начальника, внутреннее соединение его отбрасывает; с `LEFT JOIN` он остался бы с `NULL`, а сравнение с `NULL` ложно.
</details>
