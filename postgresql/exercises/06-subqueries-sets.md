# Подзапросы и множества

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

### 1. Дороже средней цены своей категории
Сколько товаров стоят дороже средней цены в своей категории? Реши коррелированным подзапросом и оконной функцией и сравни ответы.

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM products p
WHERE price > (SELECT avg(price) FROM products x WHERE x.category_id = p.category_id);

SELECT count(*) FROM (
  SELECT price, avg(price) OVER (PARTITION BY category_id) AS a FROM products) t
WHERE price > a;
```
Проверь себя: оба дают 3684. Коррелированный подзапрос формально выполняется для каждой строки; окно считает среднее за один проход по партициям. На больших таблицах разница видна в `EXPLAIN (ANALYZE)`.
</details>

### 2. Ушли, остались, пришли (EXCEPT и INTERSECT)
Сколько клиентов покупали до 2024 года, но не покупали в 2025 (ушли)? Сколько покупали и до 2024, и в 2025 (остались)? Сколько покупали в 2025 и ни разу раньше (новые)?

<details><summary>Решение</summary>

```sql
SELECT
 (SELECT count(*) FROM (SELECT customer_id FROM orders WHERE created_at <  '2024-01-01'
                        EXCEPT
                        SELECT customer_id FROM orders WHERE created_at >= '2025-01-01') t) AS churned,
 (SELECT count(*) FROM (SELECT customer_id FROM orders WHERE created_at <  '2024-01-01'
                        INTERSECT
                        SELECT customer_id FROM orders WHERE created_at >= '2025-01-01') t) AS kept,
 (SELECT count(*) FROM (SELECT customer_id FROM orders WHERE created_at >= '2025-01-01'
                        EXCEPT
                        SELECT customer_id FROM orders WHERE created_at <  '2025-01-01') t) AS new_in_2025;
```
Проверь себя: 10332, 76908, 1821. `EXCEPT` и `INTERSECT` сами убирают дубликаты (как `UNION`); версии `ALL` дубликаты сохраняют.
</details>

### 3. Заказы в каждом из трёх лет (реляционное деление)
Сколько клиентов делали заказы в каждом из годов 2023, 2024 и 2025? Затем проверь эквивалентный запрос на `NOT EXISTS` на небольшой выборке.

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM (
  SELECT customer_id FROM orders
  GROUP BY customer_id
  HAVING count(DISTINCT extract(year FROM created_at)) = 3) t;

-- «нет такого года, в котором у клиента нет заказа», только для клиентов с id <= 300
SELECT count(*) FROM customers c
WHERE c.id <= 300 AND NOT EXISTS (
  SELECT y FROM generate_series(2023, 2025) y
  WHERE NOT EXISTS (SELECT 1 FROM orders o
                    WHERE o.customer_id = c.id AND extract(year FROM o.created_at) = y));
```
Проверь себя: 68465 клиентов; во второй выборке 300 из 300. Не запускай `NOT EXISTS`-вариант на всех клиентах без индекса по `orders(customer_id)`: при проверке он работал больше шести минут и был остановлен. Вывод: «деление» через `GROUP BY ... HAVING count(DISTINCT ...)` проще и быстрее, пока набор значений мал и известен.
</details>

### 4. Ловушка NOT IN
Найди клиентов, которые никого не пригласили (их `id` нет среди значений `referred_by`). Сначала напиши `NOT IN`, потом `NOT EXISTS` и `LEFT JOIN ... IS NULL`. Почему результаты разные?

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM customers WHERE id NOT IN (SELECT referred_by FROM customers);          -- 0

SELECT count(*) FROM customers WHERE id NOT IN
  (SELECT referred_by FROM customers WHERE referred_by IS NOT NULL);                       -- 83556

SELECT count(*) FROM customers c
WHERE NOT EXISTS (SELECT 1 FROM customers r WHERE r.referred_by = c.id);                   -- 83556

SELECT count(*) FROM customers c
LEFT JOIN customers r ON r.referred_by = c.id WHERE r.id IS NULL;                          -- 83556
```
Проверь себя: 0, 83556, 83556, 83556. У 80349 клиентов `referred_by IS NULL`. Выражение `x NOT IN (…, NULL)` никогда не бывает истинным: сравнение с `NULL` даёт «неизвестно», и строка отбрасывается. Правило: с `NOT IN` и подзапросом, который может вернуть `NULL`, не работай; бери `NOT EXISTS`.
</details>

### 5. UNION и UNION ALL
Объедини списки `customer_id` из заказов со статусом `paid` и `shipped`. Сколько строк даст `UNION ALL`, сколько `UNION`? Почему так сильно различаются?

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM (
  SELECT customer_id FROM orders WHERE status = 'paid'
  UNION ALL
  SELECT customer_id FROM orders WHERE status = 'shipped') t;     -- 249687

SELECT count(*) FROM (
  SELECT customer_id FROM orders WHERE status = 'paid'
  UNION
  SELECT customer_id FROM orders WHERE status = 'shipped') t;     -- 79892
```
Проверь себя: 249687 и 79892. `UNION` убирает дубликаты по всей строке (сортировкой или хешированием), `UNION ALL` ничего не проверяет и потому дешевле. Бери `UNION ALL`, если дубликаты невозможны или не мешают.
</details>

### 6. Ловушка ALL с пустым набором
Сколько товаров стоят дороже **всех** товаров категории 3? Напиши через `> ALL (подзапрос)` и через `> (SELECT max(price) ...)`. Почему ответы разные, что говорит логика и что верно?

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM products WHERE price > ALL (SELECT price FROM products WHERE category_id = 3);        -- 10000
SELECT count(*) FROM products WHERE price > (SELECT max(price) FROM products WHERE category_id = 3);        -- 0
```
Проверь себя: 10000 и 0. В категории 3 нет товаров (товары лежат в категориях с номера 201). `x > ALL (пустой набор)` — истина для любого `x` (условие «для всех» выполняется вакуумно), а `max` пустого набора — `NULL`, и сравнение с ним ничего не пропускает. Решай, какой смысл тебе нужен, и проверяй, что набор не пуст.
</details>
