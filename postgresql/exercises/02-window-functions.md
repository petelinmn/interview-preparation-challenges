# Оконные функции

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

### 1. Номер заказа клиента
Для клиента 42 пронумеруй заказы по порядку времени (`created_at`, при равенстве `id`).

<details><summary>Решение</summary>

```sql
SELECT id, created_at::date AS d, total_amount,
       row_number() OVER (ORDER BY created_at, id) AS n
FROM orders WHERE customer_id = 42
ORDER BY n;
```
Проверь себя: первая строка — заказ 543040, 2023-01-03, n = 1.
</details>

### 2. row_number, rank, dense_rank
Для каждого клиента посчитай число заказов и выведи три вида ранга по убыванию числа заказов. Найди место, где `rank` и `dense_rank` расходятся с `row_number`.

<details><summary>Решение</summary>

```sql
WITH c AS (SELECT customer_id, count(*) AS cnt FROM orders GROUP BY 1)
SELECT customer_id, cnt,
       row_number() OVER (ORDER BY cnt DESC) AS rn,
       rank()       OVER (ORDER BY cnt DESC) AS rk,
       dense_rank() OVER (ORDER BY cnt DESC) AS dr
FROM c ORDER BY cnt DESC, customer_id
LIMIT 4 OFFSET 100;
```
Проверь себя: четыре строки со смещения 100 дают `rn` 100, 102, 103, 104 (номер 101 достался другой строке с тем же `cnt`) и `dr` 90, 91, 92, 93: ничьи сдвигают `rank` и `row_number`, `dense_rank` идёт без пропусков. У `row_number` при ничьей порядок произвольный, если не добавить `customer_id` в `ORDER BY` окна.
</details>

### 3. Доля от итога
Сумма успешных (`status = 'ok'`) платежей по способам оплаты и доля каждого способа в общей сумме, в процентах. Подсказка: окно без `PARTITION BY` над агрегатом.

<details><summary>Решение</summary>

```sql
SELECT method, sum(amount)::numeric(14,0) AS s,
       round(100 * sum(amount) / sum(sum(amount)) OVER (), 1) AS pct
FROM payments WHERE status = 'ok'
GROUP BY method ORDER BY s DESC;
```
Проверь себя: card 50.0, crypto 16.8, paypal 16.7, transfer 16.5. Окно считается после `GROUP BY`, поэтому внутри `sum(...) OVER ()` стоит агрегат `sum(amount)`.
</details>

### 4. Нарастающий итог
Для клиента 42: суммы заказов `total_amount` и нарастающая сумма по времени.

<details><summary>Решение</summary>

```sql
SELECT id, created_at::date AS d, total_amount,
       sum(total_amount) OVER (ORDER BY created_at, id) AS running
FROM orders WHERE customer_id = 42
ORDER BY created_at, id;
```
Проверь себя: 1100.63, 1115.63, 1831.15. Если в `ORDER BY` окна нет уникального ключа, строки-ровесники попадают в одну группу (`RANGE` по умолчанию) и получают одинаковый итог. Добавь `id` или задай `ROWS`.
</details>

### 5. Разрыв с предыдущим заказом
Для клиента 42: сколько дней прошло с предыдущего заказа (`lag`). У первого заказа разрыва нет.

<details><summary>Решение</summary>

```sql
SELECT id, created_at::date AS d,
       created_at::date - lag(created_at::date) OVER (ORDER BY created_at, id) AS gap_days
FROM orders WHERE customer_id = 42
ORDER BY created_at, id;
```
Проверь себя: NULL, 4, 0, 1. Третий аргумент `lag(x, 1, значение)` подставляет значение вместо NULL.
</details>

## Окна: средний уровень

### 6. Самый дорогой товар категории и его отрыв от среднего
Для каждой категории: самый дорогой товар и насколько его цена выше средней по категории. Ловушка: среднее должно считаться до отбора первой строки.

<details><summary>Решение</summary>

```sql
SELECT category_id, id, price, round(price - cat_avg, 2) AS over_avg
FROM (
  SELECT *, avg(price) OVER (PARTITION BY category_id) AS cat_avg,
            row_number() OVER (PARTITION BY category_id ORDER BY price DESC, id) AS rn
  FROM products
) x
WHERE rn = 1 ORDER BY category_id;
```
Проверь себя: категория 201 — товар 7019, 976.12, выше среднего на 735.05. Фильтр по оконной функции в `WHERE` того же уровня невозможен: окна считаются после `WHERE`, поэтому нужен подзапрос или CTE.
</details>

### 7. Скользящее среднее выручки за 7 дней
Выручка по дням (без `cancelled`) и среднее за текущий и 6 предыдущих дней.

<details><summary>Решение</summary>

```sql
WITH d AS (
  SELECT created_at::date AS dt, sum(total_amount) AS rev
  FROM orders WHERE status <> 'cancelled' GROUP BY 1
)
SELECT dt, rev::numeric(12,0) AS rev,
       round(avg(rev) OVER (ORDER BY dt ROWS BETWEEN 6 PRECEDING AND CURRENT ROW), 0) AS ma7
FROM d ORDER BY dt;
```
Проверь себя: 1402576 / 1402576, 1543890 / 1473233, 1424352 / 1456940. В первые дни окно неполное, среднее считается по тем строкам, что есть. `ROWS` считает строки, а не дни: если в данных есть пропущенные даты, используй `RANGE BETWEEN INTERVAL '6 days' PRECEDING AND CURRENT ROW` (по колонке типа `date` или `timestamp`) или заполни пропуски (задача 15).
</details>

### 8. Квартили клиентов по выручке
Раздели клиентов с заказами (без `cancelled`) на 4 равные группы по сумме заказов (`ntile`). Для каждой группы: число клиентов, минимум, максимум и общая сумма.

<details><summary>Решение</summary>

```sql
WITH t AS (
  SELECT customer_id, sum(total_amount) AS s
  FROM orders WHERE status <> 'cancelled' GROUP BY 1
), q AS (
  SELECT *, ntile(4) OVER (ORDER BY s DESC) AS tile FROM t
)
SELECT tile, count(*), min(s)::int, max(s)::int, sum(s)::bigint
FROM q GROUP BY tile ORDER BY tile;
```
Проверь себя: группы по 24775, 24775, 24775, 24774 клиента. Группа 1 приносит 1 016 746 115 из ~1,65 млрд (около 62%): сильный перекос.
</details>

### 9. Рост месяц к месяцу
Выручка по месяцам (без `cancelled`) и изменение к предыдущему месяцу в процентах.

<details><summary>Решение</summary>

```sql
WITH m AS (
  SELECT date_trunc('month', created_at)::date AS mon, sum(total_amount) AS rev
  FROM orders WHERE status <> 'cancelled' GROUP BY 1
)
SELECT mon, rev::bigint,
       round(100 * (rev / lag(rev) OVER (ORDER BY mon) - 1), 1) AS pct
FROM m ORDER BY mon;
```
Проверь себя: 2023-01 — 46620435 и NULL, 2023-02 — −8.0, 2023-03 — +10.0, 2023-04 — −3.3.
</details>

### 10. Серии подряд идущих месяцев (gaps and islands)
Для клиентов 90000–90010 найди непрерывные серии месяцев, в которых были заказы: начало, конец, длина. Идея: из месяца вычесть его порядковый номер — у соседних месяцев разность одна и та же.

<details><summary>Решение</summary>

```sql
WITH m AS (
  SELECT DISTINCT customer_id, date_trunc('month', created_at)::date AS mon
  FROM orders WHERE customer_id BETWEEN 90000 AND 90010
), g AS (
  SELECT *, mon - (row_number() OVER (PARTITION BY customer_id ORDER BY mon) * interval '1 month') AS grp
  FROM m
)
SELECT customer_id, min(mon) AS start_mon, max(mon) AS end_mon, count(*) AS months
FROM g GROUP BY customer_id, grp
ORDER BY months DESC, customer_id;
```
Проверь себя: самая длинная серия — клиент 90006, 2025-04…2025-06 (3 месяца). Без `DISTINCT` два заказа в месяце сломают нумерацию.
</details>
