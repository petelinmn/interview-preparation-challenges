# Соединения

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

### 1. EXISTS и NOT EXISTS
Сколько клиентов отменяли заказы (`cancelled`), но ни разу не получили заказ (`delivered`)?

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM customers c
WHERE EXISTS     (SELECT 1 FROM orders o WHERE o.customer_id = c.id AND o.status = 'cancelled')
  AND NOT EXISTS (SELECT 1 FROM orders o WHERE o.customer_id = c.id AND o.status = 'delivered');
```
Проверь себя: 2496. Семиджойн (`EXISTS`) не размножает строки: клиент выводится один раз, сколько бы подходящих заказов у него ни было. С обычным `JOIN` пришлось бы добавлять `DISTINCT`.
</details>

### 2. Два самых дорогих товара каждой категории (LATERAL)
Для каждой категории, в которой есть товары, выведи два самых дорогих товара (при равенстве цен — по `id`). Какую форму соединения выбрать, чтобы категории без товаров остались в результате?

<details><summary>Решение</summary>

```sql
SELECT c.id AS category, p.id, p.price
FROM categories c
CROSS JOIN LATERAL (
    SELECT id, price FROM products
    WHERE category_id = c.id
    ORDER BY price DESC, id LIMIT 2
) p
ORDER BY c.id, p.price DESC;
```
Проверь себя: 128 строк; для категории 201 это товары 7019 (976.12) и 4529 (965.98), для 202 — 2023 (831.22) и 2300 (824.09), для 203 — 9231 (989.55) и 3394 (976.99). В `categories` 104 строки, из них 40 без товаров. Чтобы сохранить и их, замени `CROSS JOIN LATERAL ... p` на `LEFT JOIN LATERAL (...) p ON true`: получится 168 строк, у категорий без товаров поля `p` будут `NULL`. `LATERAL` позволяет подзапросу ссылаться на столбцы таблицы слева; это идиома «top-N на группу».
</details>

### 3. Последний заказ клиента (DISTINCT ON)
Для клиентов с `id` от 1 до 5 выведи последний заказ каждого: `id`, дату и сумму. Решение без оконных функций.

<details><summary>Решение</summary>

```sql
SELECT DISTINCT ON (customer_id) customer_id, id, created_at::date AS d, total_amount
FROM orders WHERE customer_id <= 5
ORDER BY customer_id, created_at DESC, id DESC;
```
Проверь себя: клиент 1 — заказ 903053 от 2025-12-30 на 2852.09; клиент 5 — заказ 892210 от 2025-12-29 на 2359.83. `DISTINCT ON (x)` оставляет первую строку каждой группы по `x` в порядке `ORDER BY`, который обязан начинаться с `x`. Это расширение PostgreSQL, в стандарте SQL его нет.
</details>

### 4. Кто покупал в 2023, в 2024 или в обоих годах (FULL JOIN)
Разбей клиентов на три группы: только в 2023, только в 2024, в обоих годах. Сколько в каждой?

<details><summary>Решение</summary>

```sql
WITH a AS (SELECT DISTINCT customer_id FROM orders
           WHERE created_at >= '2023-01-01' AND created_at < '2024-01-01'),
     b AS (SELECT DISTINCT customer_id FROM orders
           WHERE created_at >= '2024-01-01' AND created_at < '2025-01-01')
SELECT CASE WHEN a.customer_id IS NULL THEN 'only 2024'
            WHEN b.customer_id IS NULL THEN 'only 2023'
            ELSE 'both' END AS grp,
       count(*)
FROM a FULL JOIN b USING (customer_id)
GROUP BY 1 ORDER BY 1;
```
Проверь себя: `both` — 76921, `only 2023` — 10319, `only 2024` — 10411. С `USING` склеенный столбец `customer_id` берёт значение с любой стороны, поэтому для проверки «чего нет» нужны `a.customer_id` и `b.customer_id`.
</details>

### 5. Зарплата больше, чем у начальника (self-join)
Сколько сотрудников получают больше своего непосредственного руководителя? Покажи трёх с самым большим превышением.

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM employees e
JOIN employees m ON m.id = e.manager_id
WHERE e.salary > m.salary;

SELECT e.id, e.salary, m.id AS mgr, m.salary AS mgr_salary
FROM employees e JOIN employees m ON m.id = e.manager_id
WHERE e.salary > m.salary
ORDER BY e.salary - m.salary DESC LIMIT 3;
```
Проверь себя: 151. Топ: сотрудник 193 (147200.44) при начальнике 166 (30579.54), затем 250 и 164, оба при начальнике 60 (32201.16). Главный без начальника (`manager_id IS NULL`) выпадает из внутреннего `JOIN`.
</details>

### 6. Распределение оценок с нулями (generate_series + LEFT JOIN)
Для товара 8439 покажи число отзывов с каждой оценкой от 1 до 5. Оценки, которых нет, должны быть в результате с нулём.

<details><summary>Решение</summary>

```sql
SELECT r.rating, count(rv.id) AS reviews
FROM generate_series(1, 5) AS r(rating)
LEFT JOIN reviews rv ON rv.rating = r.rating AND rv.product_id = 8439
GROUP BY r.rating ORDER BY r.rating;
```
Проверь себя: оценки 1…5 дают 0, 1, 2, 6, 2 (всего 11). Ловушка: условие `product_id = 8439` должно стоять в `ON`, а не в `WHERE`, иначе `WHERE` отбросит строки с `NULL` и нули пропадут. И считай `count(rv.id)`, а не `count(*)`: `count(*)` посчитал бы и «пустую» строку.
</details>
