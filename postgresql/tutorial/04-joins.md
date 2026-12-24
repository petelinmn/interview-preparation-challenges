# Урок 4. `JOIN`: соединение таблиц

Время: ~50 минут. Схема и запуск: [README](../README.md).

## C# → SQL

| LINQ / EF Core | SQL |
|---|---|
| `orders.Include(o => o.Customer)` | `orders o JOIN customers c ON c.id = o.customer_id` |
| `from o in orders join c in customers on o.CustomerId equals c.Id` | `INNER JOIN` |
| `join ... into g from x in g.DefaultIfEmpty()` | `LEFT JOIN` |
| `customers.Where(c => !c.Orders.Any())` | `LEFT JOIN ... WHERE o.id IS NULL` или `NOT EXISTS` |
| `SelectMany` по навигации | `JOIN` (размножает строки) |
| вложенный `from a in A from b in B` без условия | `CROSS JOIN` |
| `employees` и `employees.Manager` | self-join: та же таблица под двумя псевдонимами |

## Главное

**`JOIN` строит пары строк.** `A JOIN B ON условие` берёт все пары, для которых условие истинно. Строка `A` с несколькими подходящими строками `B` **размножается**: это основа ошибки «суммы стали больше» (`sum` после соединения «один ко многим» считает значение родителя много раз).

**Виды:**
* `INNER JOIN` (просто `JOIN`) — только пары с совпадением;
* `LEFT JOIN` — все строки слева; справа `NULL`, если пары нет;
* `RIGHT JOIN` — зеркально (почти не нужен: меняй таблицы местами);
* `FULL JOIN` — все строки обеих таблиц;
* `CROSS JOIN` — все комбинации (A × B), без `ON`.

**Где условие: `ON` или `WHERE`?** Для `INNER JOIN` — без разницы. Для `LEFT JOIN` — принципиально: условие на **правую** таблицу в `WHERE` (`WHERE o.status = 'paid'`) отбрасывает строки с `NULL` и превращает `LEFT` в `INNER`. Если нужно «подключить только оплаченные, но сохранить всех клиентов», условие идёт в `ON`: `LEFT JOIN orders o ON o.customer_id = c.id AND o.status = 'paid'`.

**Антиджойн** («нет связанных строк»): `LEFT JOIN ... WHERE правая.pk IS NULL` или `NOT EXISTS (...)` (урок 5). Оба варианта PostgreSQL выполняет одинаково эффективно; `NOT IN` опасен из-за `NULL`.

**Псевдонимы обязательны** для self-join и удобны всегда. Все колонки с общим именем уточняй: `o.id`, `c.id`. `USING (customer_id)` — короткая форма равенства одноимённых колонок (в результате колонка одна).

**Внешние ключи не создают индексов.** Первичный ключ индексируется автоматически, а `orders.customer_id` — нет. `JOIN` по такой колонке на больших таблицах требует индекса (урок 10).

**Порядок соединений** в тексте не определяет порядок выполнения: планировщик сам выбирает порядок и алгоритм (Nested Loop, Hash Join, Merge Join).

**Соединяй по ключам, а не по «похожим» значениям**, и проверяй кратность связи («один-к-одному», «один-ко-многим») до агрегации.

## Примеры

Заказы клиента со страной (`INNER JOIN` по двум ключам):

```sql
SELECT o.id AS order_id, o.status, c.full_name, co.name AS country
FROM orders o
JOIN customers c  ON c.id = o.customer_id
JOIN countries co ON co.code = c.country_code
WHERE o.customer_id = 42
ORDER BY o.id
LIMIT 3;
```

Результат:

```text
 order_id |  status   |  full_name  |    country
----------+-----------+-------------+---------------
      304 | delivered | Customer 42 | United States
      812 | shipped   | Customer 42 | United States
     1032 | shipped   | Customer 42 | United States
(3 rows)
```

`LEFT JOIN`: клиенты 99990–99994 и число их заказов (`LEFT JOIN` сохраняет клиента, даже если заказов нет):

```sql
SELECT c.id, count(o.id) AS orders
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id
WHERE c.id BETWEEN 99990 AND 99994
GROUP BY c.id
ORDER BY c.id;
```

Результат:

```text
  id   | orders
-------+--------
 99990 |      1
 99991 |      1
 99992 |      1
 99993 |      7
 99994 |      2
(5 rows)
```

Условие в `ON` против `WHERE` в `LEFT JOIN`:

```sql
SELECT c.id,
       count(o.id) AS paid_orders_on
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id AND o.status = 'paid'
WHERE c.id BETWEEN 99990 AND 99994
GROUP BY c.id
ORDER BY c.id;
```

Результат:

```text
  id   | paid_orders_on
-------+----------------
 99990 |              1
 99991 |              0
 99992 |              0
 99993 |              1
 99994 |              0
(5 rows)
```

```sql
-- условие в WHERE: клиенты без оплаченных заказов пропали
SELECT c.id, count(o.id) AS paid_orders_where
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id
WHERE c.id BETWEEN 99990 AND 99994 AND o.status = 'paid'
GROUP BY c.id
ORDER BY c.id;
```

Результат:

```text
  id   | paid_orders_where
-------+-------------------
 99990 |                 1
 99993 |                 1
(2 rows)
```

Размножение строк: сумма заказа «задваивается» после соединения с позициями.

```sql
SELECT o.id, o.total_amount,
       count(*)           AS rows_after_join,
       sum(o.total_amount) AS wrong_sum
FROM orders o
JOIN order_items oi ON oi.order_id = o.id
WHERE o.id IN (1, 2, 3)
GROUP BY o.id, o.total_amount
ORDER BY o.id;
```

Результат:

```text
 id | total_amount | rows_after_join | wrong_sum
----+--------------+-----------------+-----------
  1 |      3112.16 |               2 |   6224.32
  2 |       107.29 |               2 |    214.58
  3 |      3085.99 |               5 |  15429.95
(3 rows)
```

Self-join: сотрудник и его руководитель.

```sql
SELECT e.id, e.full_name AS employee, m.full_name AS manager
FROM employees e
LEFT JOIN employees m ON m.id = e.manager_id
ORDER BY e.id
LIMIT 4;
```

Результат:

```text
 id |  employee  |  manager
----+------------+------------
  1 | Employee 1 |
  2 | Employee 2 | Employee 1
  3 | Employee 3 | Employee 2
  4 | Employee 4 | Employee 3
(4 rows)
```

## Упражнения

### 1. Товары с категориями
Выведи 5 первых по `id` товаров: `id`, название товара, название категории.

<details><summary>Решение</summary>

```sql
SELECT p.id, p.name AS product, c.name AS category
FROM products p
JOIN categories c ON c.id = p.category_id
ORDER BY p.id
LIMIT 5;
```

Результат:

```text
 id |  product  | category
----+-----------+----------
  1 | Product 1 | Leaf 54
  2 | Product 2 | Leaf 47
  3 | Product 3 | Leaf 28
  4 | Product 4 | Leaf 25
  5 | Product 5 | Leaf 1
(5 rows)
```
</details>

### 2. Клиенты без заказов
Сколько клиентов не сделали ни одного заказа? Решение через `LEFT JOIN ... IS NULL`.

<details><summary>Решение</summary>

```sql
SELECT count(*) AS no_orders
FROM customers c
LEFT JOIN orders o ON o.customer_id = c.id
WHERE o.id IS NULL;
```

Результат:

```text
 no_orders
-----------
       528
(1 row)
```

`o.id IS NULL` истинно только для «пустой» правой стороны: `id` — первичный ключ и сам `NULL` быть не может. Проверять нужно колонку, которая не бывает `NULL` в реальных строках.
</details>

### 3. Выручка по странам
Для оплаченных и выполненных заказов (`paid`, `shipped`, `delivered`) выведи страну клиента (название), число заказов и выручку. Топ-5 стран по выручке.

<details><summary>Решение</summary>

```sql
SELECT co.name AS country, count(*) AS orders, sum(o.total_amount) AS revenue
FROM orders o
JOIN customers c  ON c.id = o.customer_id
JOIN countries co ON co.code = c.country_code
WHERE o.status IN ('paid', 'shipped', 'delivered')
GROUP BY co.name
ORDER BY revenue DESC
LIMIT 5;
```

Результат:

```text
    country     | orders |   revenue
----------------+--------+--------------
 United States  | 216995 | 412079220.06
 Germany        |  86647 | 162560636.43
 France         |  67381 | 127758931.75
 United Kingdom |  59235 | 111873760.59
 Italy          |  47860 |  90242034.69
(5 rows)
```
</details>

### 4. Товары, которых никогда не заказывали
Сколько товаров ни разу не встречались в `order_items`? Сколько среди них активных?

<details><summary>Решение</summary>

```sql
SELECT count(*) AS never_ordered,
       count(*) FILTER (WHERE p.active) AS active_never_ordered
FROM products p
LEFT JOIN order_items oi ON oi.product_id = p.id
WHERE oi.id IS NULL;
```

Результат:

```text
 never_ordered | active_never_ordered
---------------+----------------------
             0 |                    0
(1 row)
```
</details>

### 5. Ловушка размножения строк
Проверь: сумма `total_amount` по заказам статуса `paid` и та же сумма после `JOIN order_items`. Почему они разные? Как посчитать правильно, если нужны колонки из `order_items`?

<details><summary>Решение</summary>

```sql
SELECT (SELECT sum(total_amount) FROM orders WHERE status = 'paid') AS correct,
       (SELECT sum(o.total_amount) FROM orders o JOIN order_items oi ON oi.order_id = o.id WHERE o.status = 'paid') AS inflated;
```

Результат:

```text
   correct    |   inflated
--------------+--------------
 235774473.04 | 865379414.62
(1 row)
```

Заказ с тремя позициями после соединения даёт три строки, и его `total_amount` суммируется трижды. Правила: агрегируй родителя **до** соединения (подзапрос или CTE) или считай по уникальным заказам, либо агрегируй позиции отдельно и соединяй результат.

```sql
SELECT o.status, count(*) AS orders, sum(i.items_total) AS items_revenue
FROM orders o
JOIN (SELECT order_id, sum(quantity * unit_price) AS items_total FROM order_items GROUP BY order_id) i ON i.order_id = o.id
WHERE o.status = 'paid'
GROUP BY o.status;
```

Результат:

```text
 status | orders | items_revenue
--------+--------+---------------
 paid   | 124792 |  235774473.04
(1 row)
```
</details>

### 6. Иерархия сотрудников
Для 5 сотрудников с наименьшим `id`, у которых есть руководитель, выведи имя сотрудника, имя руководителя и имя руководителя руководителя (может отсутствовать).

<details><summary>Решение</summary>

```sql
SELECT e.full_name AS employee, m.full_name AS manager, mm.full_name AS grand_manager
FROM employees e
JOIN employees m       ON m.id = e.manager_id
LEFT JOIN employees mm ON mm.id = m.manager_id
ORDER BY e.id
LIMIT 5;
```

Результат:

```text
  employee  |  manager   | grand_manager
------------+------------+---------------
 Employee 2 | Employee 1 |
 Employee 3 | Employee 2 | Employee 1
 Employee 4 | Employee 3 | Employee 2
 Employee 5 | Employee 1 |
 Employee 6 | Employee 2 | Employee 1
(5 rows)
```

Для произвольной глубины используется рекурсивный CTE (урок 6).
</details>
