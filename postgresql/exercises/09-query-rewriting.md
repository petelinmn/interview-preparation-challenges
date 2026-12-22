# Переписать запрос

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

Временные индексы создаются и удаляются в самой задаче. Если ты уже создавал индексы по заданиям из [README](../README.md), время будет другим: ориентируйся на форму плана и результат, а не на миллисекунды.

### 1. Пагинация: OFFSET и keyset
Выведи страницу заказов по `(created_at, id)`: три строки после первых 20000. Сначала с `OFFSET 20000`, потом так, чтобы не читать пропущенные строки.

<details><summary>Решение</summary>

```sql
SELECT id, created_at FROM orders ORDER BY created_at, id OFFSET 20000 LIMIT 3;

-- keyset: от последней строки предыдущей страницы
SELECT id, created_at FROM orders
WHERE (created_at, id) > (SELECT created_at, id FROM orders ORDER BY created_at, id OFFSET 19999 LIMIT 1)
ORDER BY created_at, id LIMIT 3;
```
Проверь себя: оба запроса дают строки `346160`, `570918`, `154791` (даты 2023-01-22 23:58:49, 2023-01-23 00:00:06, 2023-01-23 00:00:16). В приложении значения последней строки страницы приходят от клиента, и подзапрос с `OFFSET` не нужен (он здесь только для проверки). С индексом `(created_at, id)` keyset-запрос читает три строки, а `OFFSET` читает и отбрасывает все предыдущие; чем глубже страница, тем больше разница. Порядок должен быть однозначным: поэтому `id` в сортировке.
</details>

### 2. Условие, которое видит индекс
Посчитай заказы за 2024-05-01 запросом с `date_trunc('day', created_at) = '2024-05-01'` и запросом с диапазоном. Создай индекс по `created_at`, сравни планы. Потом попробуй индекс по `date_trunc('day', created_at)` и объясни ошибку; найди рабочую форму. Индексы удали.

<details><summary>Решение</summary>

```sql
CREATE INDEX tmp_orders_created ON orders (created_at);
ANALYZE orders;

EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF)
SELECT count(*) FROM orders WHERE date_trunc('day', created_at) = '2024-05-01';
EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF)
SELECT count(*) FROM orders WHERE created_at >= '2024-05-01' AND created_at < '2024-05-02';

CREATE INDEX tmp_bad ON orders (date_trunc('day', created_at));    -- ERROR: ... must be marked IMMUTABLE

CREATE INDEX tmp_orders_day ON orders (((created_at AT TIME ZONE 'UTC')::date));
EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF)
SELECT count(*) FROM orders WHERE (created_at AT TIME ZONE 'UTC')::date = '2024-05-01';

DROP INDEX tmp_orders_created, tmp_orders_day;
```
Проверь себя: первый запрос — `Parallel Seq Scan` (читает всю таблицу, `Rows Removed by Filter: 333027` на процесс), около 100 мс; второй — `Index Only Scan using tmp_orders_created`, 919 строк, около 0.4 мс. Индекс по `date_trunc('day', created_at)` не создаётся: для `timestamptz` функция зависит от часового пояса сеанса и помечена как `STABLE`, а в индексе допустимы только `IMMUTABLE`. Форма `(created_at AT TIME ZONE 'UTC')::date` фиксирует пояс и работает: `Bitmap Index Scan`, около 2 мс, тоже 919 строк. Запрос обязан использовать то же выражение. Предпочитай диапазон: он работает с обычным индексом по столбцу.
</details>

### 3. OR и дубликаты при замене на UNION
Посчитай клиентов из `US` **или** VIP. Перепиши `OR` на два запроса, объединённых `UNION` и `UNION ALL`. Какой вариант верен и почему второй ошибается? Как сделать `UNION ALL` верным?

<details><summary>Решение</summary>

```sql
SELECT count(*) FROM customers WHERE country_code = 'US' OR is_vip;                                     -- 32301

SELECT count(*) FROM (SELECT id FROM customers WHERE country_code = 'US'
                      UNION
                      SELECT id FROM customers WHERE is_vip) t;                                         -- 32301

SELECT count(*) FROM (SELECT id FROM customers WHERE country_code = 'US'
                      UNION ALL
                      SELECT id FROM customers WHERE is_vip) t;                                         -- 33744

SELECT count(*) FROM (SELECT id FROM customers WHERE country_code = 'US'
                      UNION ALL
                      SELECT id FROM customers WHERE is_vip AND country_code <> 'US') t;                -- 32301
```
Проверь себя: 32301, 32301, 33744, 32301. VIP-клиенты из США попадают в оба запроса, и `UNION ALL` считает их дважды (разница 1443 строки). Исправление — сделать условия взаимоисключающими (`AND country_code <> 'US'`) либо взять `UNION`, который убирает дубликаты. На этой таблице планировщик читает всё одним `Seq Scan` примерно за 15 мс; переписывание `OR` на `UNION` ускоряет запрос, когда на каждую ветку есть свой индекс и таблица большая. Измеряй, а не угадывай.
</details>
