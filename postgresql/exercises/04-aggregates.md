# Агрегаты и группировки

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

### 1. Счётчики по условию (FILTER)
Для каждого статуса заказа выведи число заказов, выручку и число «крупных» заказов (`total_amount > 500`). Отсортируй по выручке по убыванию. Одним проходом по таблице, без подзапросов.

<details><summary>Решение</summary>

```sql
SELECT status, count(*) AS orders, sum(total_amount) AS revenue,
       count(*) FILTER (WHERE total_amount > 500) AS big_orders
FROM orders GROUP BY status ORDER BY revenue DESC;
```
Проверь себя: `delivered` — 500263 заказа, выручка 945071855.52, крупных 379983; `cancelled` — 124941, 235842803.90, 94924; в последней строке `new` — 125109 заказов.
</details>

### 2. Клиенты со всеми статусами (HAVING)
Сколько клиентов имеют заказы в каждом из пяти статусов?

<details><summary>Решение</summary>

```sql
SELECT count(*) AS customers_with_all_statuses
FROM (SELECT customer_id FROM orders
      GROUP BY customer_id HAVING count(DISTINCT status) = 5) t;
```
Проверь себя: 18413. `HAVING` фильтрует группы после агрегирования, `WHERE` — строки до него; условие на `count(...)` в `WHERE` не напишешь.
</details>

### 3. Итоги по году и кварталу (ROLLUP)
Число заказов по годам и кварталам с промежуточным итогом по каждому году и общим итогом. Отличи строки итогов от обычных функцией `grouping()`.

<details><summary>Решение</summary>

```sql
SELECT extract(year FROM created_at)::int AS y,
       extract(quarter FROM created_at)::int AS q,
       count(*) AS orders,
       grouping(extract(year FROM created_at), extract(quarter FROM created_at)) AS g
FROM orders
GROUP BY ROLLUP (extract(year FROM created_at), extract(quarter FROM created_at))
ORDER BY y NULLS LAST, q NULLS LAST;
```
Проверь себя: 16 строк. 2023 Q1 — 82356 заказов; итог за 2023 — `q` пуст, `g = 1`, 333219; последняя строка — общий итог 1000000, `g = 3`. `grouping()` — битовая маска: какие столбцы свёрнуты в этой строке. Обычный `NULL` в данных от свёрнутого отличается только ею.
</details>

### 4. Все комбинации итогов (CUBE и GROUPING SETS)
Число платежей по способу оплаты и статусу, плюс итоги по способу, по статусу и общий. Затем напиши то же через `GROUPING SETS`.

<details><summary>Решение</summary>

```sql
SELECT method, status, count(*) AS payments, grouping(method, status) AS g
FROM payments GROUP BY CUBE (method, status) ORDER BY g, method, status;

-- то же явно:
SELECT method, status, count(*)
FROM payments
GROUP BY GROUPING SETS ((method, status), (method), (status), ());
```
Проверь себя: 20 строк (12 деталей + 4 итога по способу + 3 по статусу + 1 общий). `card / ok` — 356400; итог по `card` — 428381; по статусу `failed` — 21783; общий — 857411. `CUBE (a, b)` — это все четыре набора группировки; `ROLLUP (a, b)` — только `(a, b)`, `(a)`, `()`.
</details>

### 5. Медиана, перцентиль, мода
Для каждого статуса заказа найди медиану и 90-й перцентиль суммы заказа (округли до копеек) и клиента, который встречается чаще всех.

<details><summary>Решение</summary>

```sql
SELECT status,
       round(percentile_cont(0.5) WITHIN GROUP (ORDER BY total_amount)::numeric, 2) AS median,
       round(percentile_cont(0.9) WITHIN GROUP (ORDER BY total_amount)::numeric, 2) AS p90,
       mode() WITHIN GROUP (ORDER BY customer_id) AS top_customer
FROM orders GROUP BY status ORDER BY status;
```
Проверь себя: `delivered` — медиана 1484.88, p90 4229.69; `new` — 1471.77 и 4225.53; `top_customer` во всех строках равен 1. `percentile_cont` интерполирует между соседними значениями и возвращает `double precision` (отсюда `::numeric` перед `round`), `percentile_disc` берёт реальное значение из набора.
</details>

### 6. Сводная таблица (pivot)
Для каждого способа оплаты выведи в столбцах число платежей `ok`, `failed`, `refunded` и процент неудачных.

<details><summary>Решение</summary>

```sql
SELECT method,
       count(*) FILTER (WHERE status = 'ok')       AS ok,
       count(*) FILTER (WHERE status = 'failed')   AS failed,
       count(*) FILTER (WHERE status = 'refunded') AS refunded,
       round(100.0 * count(*) FILTER (WHERE status = 'failed') / count(*), 2) AS failed_pct
FROM payments GROUP BY method ORDER BY method;
```
Проверь себя: `card` — 356400 / 10939 / 61042 и 2.55 %; `transfer` — 118497 / 3564 / 20418 и 2.50 %. Стандартного `PIVOT` в PostgreSQL нет: набор столбцов должен быть известен заранее, и для этого используют условную агрегацию.
</details>

### 7. «Все заказы доставлены» (bool_and)
Найди клиентов, у которых все заказы в статусе `delivered`. Сколько их? Назови первых трёх с не менее чем пятью заказами. Подумай: попадут ли сюда клиенты без заказов?

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM (
  SELECT customer_id FROM orders
  GROUP BY customer_id HAVING bool_and(status = 'delivered')) t;

SELECT customer_id, count(*) AS orders
FROM orders GROUP BY customer_id
HAVING bool_and(status = 'delivered') AND count(*) >= 5
ORDER BY customer_id LIMIT 3;
```
Проверь себя: 4915 клиентов; первые три — 12802 (8 заказов), 13293 (7), 14560 (10). Клиенты без заказов (их 528) не попадают: группы строятся по строкам `orders`, а для пустого набора `bool_and` даёт `NULL`, не `true`. Чтобы учесть их, нужен `LEFT JOIN` от `customers`.
</details>
