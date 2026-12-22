# jsonb, массивы, даты, текст

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

### 1. Фильтр и агрегаты по jsonb
В `products.attrs` лежат ключи `color`, `tags` и `weight_g`. Найди: число товаров каждого цвета; число красных товаров с тегом `premium` (через оператор содержания); число товаров тяжелее 4000 г; средний вес по тегам.

<details><summary>Решение</summary>

```sql
SELECT attrs->>'color' AS color, count(*) FROM products GROUP BY 1 ORDER BY 2 DESC, 1;

SELECT count(*) FROM products WHERE attrs @> '{"color": "red", "tags": "premium"}';

SELECT count(*) FROM products WHERE (attrs->>'weight_g')::int > 4000;

SELECT attrs->>'tags' AS tag, round(avg((attrs->>'weight_g')::int)) AS avg_w, count(*)
FROM products GROUP BY 1 ORDER BY 1;
```
Проверь себя: `white` 2034, `red` 2033, `green` 2021, `blue` 1960, `black` 1952; `red` + `premium` — 419; тяжелее 4000 г — 2129; по тегам `eco` — средний вес 2544 (2027 товаров), `premium` — 2629 (2006). `->` возвращает `jsonb`, `->>` — `text`: для числовых сравнений нужно приведение. `@>` можно ускорить GIN-индексом (задание 7 из README).
</details>

### 2. Изменение jsonb без записи в таблицу
Для товара 1 получи в выборке: `attrs` с добавленным ключом `price_band` (`low`, если цена меньше 100, иначе `high`); `attrs` без ключа `weight_g`; `attrs` с цветом `green`. Затем посчитай товары, у которых вес между 4000 и 4100 через `jsonb_path_exists`.

<details><summary>Решение</summary>

```sql
SELECT attrs || jsonb_build_object('price_band', CASE WHEN price < 100 THEN 'low' ELSE 'high' END) AS enriched,
       attrs - 'weight_g'                  AS no_weight,
       jsonb_set(attrs, '{color}', '"green"') AS recolored
FROM products WHERE id = 1;

SELECT count(*) FROM products
WHERE jsonb_path_exists(attrs, '$.weight_g ? (@ > 4000 && @ < 4100)');
```
Проверь себя: `enriched` = `{"tags": "premium", "color": "red", "weight_g": 972, "price_band": "high"}`; `no_weight` = `{"tags": "premium", "color": "red"}`; `recolored` содержит `"color": "green"`; в последнем запросе 200 товаров. Новое значение в `jsonb_set` — это JSON, поэтому строка берётся в кавычки внутри кавычек: `'"green"'`. Это функции, они возвращают новое значение и ничего не меняют в таблице.
</details>

### 3. Массивы: array_agg, unnest, ANY
Для клиента 42 собери по месяцам первого квартала 2023 года массив `id` заказов (в порядке времени) и их число. Затем: посчитай заказы клиентов 1, 2 и 3 через `= ANY (массив)`. Наконец, для списка клиентов `1, 2, 999999` выведи число заказов каждого, включая нулевое.

<details><summary>Решение</summary>

```sql
SELECT date_trunc('month', created_at)::date AS m,
       array_agg(id ORDER BY created_at) AS ids,
       count(*) AS n
FROM orders WHERE customer_id = 42 AND created_at < '2023-04-01'
GROUP BY 1 ORDER BY 1;

SELECT count(*) FROM orders WHERE customer_id = ANY (ARRAY[1, 2, 3]);

SELECT u.id, count(o.id)
FROM unnest(ARRAY[1, 2, 999999]) AS u(id)
LEFT JOIN orders o ON o.customer_id = u.id
GROUP BY u.id ORDER BY u.id;
```
Проверь себя: у клиента 42 по месяцам 13, 14 и 13 заказов (январь начинается с `543040, 334146, 339511`); вторая выборка — 15614; третья — 10129, 3160 и 0. `unnest` превращает массив в набор строк, что позволяет присоединять к нему таблицы так же, как к `generate_series`.
</details>

### 4. Даты и интервалы
Найди средний срок от создания до отправки заказа в часах по статусам (только отправленные). Сколько заказов отправлено меньше чем за сутки? Сколько заказов создано 2024-05-01? Напиши это двумя способами: через `date_trunc` и через диапазон.

<details><summary>Решение</summary>

```sql
SELECT status,
       count(*) FILTER (WHERE shipped_at IS NOT NULL) AS shipped,
       round(avg(extract(epoch FROM shipped_at - created_at) / 3600)::numeric, 1) AS avg_hours
FROM orders GROUP BY status ORDER BY status;

SELECT count(*) FROM orders WHERE shipped_at - created_at < interval '1 day';

SELECT count(*) FROM orders WHERE date_trunc('day', created_at) = '2024-05-01';
SELECT count(*) FROM orders WHERE created_at >= '2024-05-01' AND created_at < '2024-05-02';
```
Проверь себя: у `delivered` 500263 отправленных и в среднем 60.1 ч; у `shipped` — 124895 и 59.9 ч; у остальных статусов отправленных нет и среднее `NULL`. Меньше суток — 124953. Оба запроса за 2024-05-01 дают 919 (сеанс идёт в `UTC`; в другом часовом поясе границы суток сдвинутся). Не пиши `round(interval, n)`: такой функции нет, переводи интервал в число через `extract(epoch ...)`.
</details>

### 5. Текст: substring, regexp, LIKE
Название города — `City N`. Раздели клиентов на корзины по номеру города шириной 25 (0–24, 25–49, …) и посчитай их. Затем найди клиентов с именем `Customer 1xx` (ровно три цифры, начиная с 1) регулярным выражением и через `LIKE`.

<details><summary>Решение</summary>

```sql
SELECT (substring(city from '\d+'))::int / 25 * 25 AS bucket, count(*)
FROM customers GROUP BY 1 ORDER BY 1;

SELECT count(*) FROM customers WHERE full_name ~ '^Customer 1\d{2}$';
SELECT count(*) FROM customers WHERE full_name LIKE 'Customer 1__';
```
Проверь себя: 13 корзин (от 0 до 300); корзина 0 — 7957, корзина 25 — 8417, корзина 300 — 357 клиентов (последний номер города 300). Оба варианта поиска дают 100. `~` — регулярное выражение, `LIKE` — шаблон (`_` — один символ, `%` — любое число). Регулярное выражение гибче, но индекс `btree` не поможет ни тому, ни другому с шаблоном, начинающимся с символа подстановки.
</details>
