# Представления, функции и триггеры

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

**Правила безопасности.** Функции и триггеры живут в схеме `public`, поэтому все объекты названы с префиксом `tmp_`, а в конце каждой задачи есть `DROP`: выполняй его, чтобы `shop` остался прежним. Там, где хватает временной таблицы, используется `CREATE TEMP TABLE`. Данные таблиц `shop` задачи не меняют, кроме задачи 9: она вставляет и удаляет одну строку `orders`.

### 1. Представление и обновляемое представление
Создай представление `tmp_vip_orders` (заказы VIP-клиентов: `id`, `customer_id`, `total_amount`) и посчитай по нему число заказов и выручку. Потом на временной таблице `prod_c` (20 товаров) сделай обновляемое представление «активные товары дешевле 100» с `WITH CHECK OPTION`. Что будет при вставке товара за 500? Можно ли обновлять представление с `GROUP BY`?

<details><summary>Решение</summary>

```sql
CREATE VIEW tmp_vip_orders AS
SELECT o.id, o.customer_id, o.total_amount
FROM orders o JOIN customers c ON c.id = o.customer_id
WHERE c.is_vip;
SELECT count(*), sum(total_amount) FROM tmp_vip_orders;       -- 47437, 90014926.91
EXPLAIN (COSTS OFF) SELECT * FROM tmp_vip_orders WHERE id = 5;
DROP VIEW tmp_vip_orders;

CREATE TEMP TABLE prod_c AS SELECT id, name, price, active FROM products WHERE id <= 20;
CREATE TEMP VIEW active_cheap AS
SELECT * FROM prod_c WHERE active AND price < 100 WITH CHECK OPTION;
INSERT INTO active_cheap VALUES (1001, 'x', 500, true);   -- ERROR: new row violates check option for view "active_cheap"
INSERT INTO active_cheap VALUES (1002, 'x', 50, true);    -- ok
UPDATE active_cheap SET price = 999 WHERE id = 1002;      -- ERROR: new row violates check option

CREATE TEMP VIEW agg_v AS SELECT active, count(*) AS n FROM prod_c GROUP BY active;
UPDATE agg_v SET n = 0;   -- ERROR: cannot update view "agg_v" ... Views containing GROUP BY are not automatically updatable.
```
Проверь себя: 47437 заказов на 90014926.91; в `active_cheap` 11 строк; обе проверки `CHECK OPTION` отклонены, товар 1002 остался с ценой 50.00. План запроса к обычному представлению показывает соединение `orders` и `customers` напрямую: представление — это подставляемый запрос, а не хранилище, поэтому фильтр `id = 5` спускается внутрь и использует индекс. Простое представление (одна таблица, без агрегатов, `DISTINCT`, `LIMIT`) обновляемо автоматически; `WITH CHECK OPTION` не даёт строке «выйти» из представления. Сложные случаи закрывают триггеры `INSTEAD OF`.
</details>

### 2. SQL-функция и инлайнинг
Напиши функцию `tmp_gross(net, vat default 0.2)`, которая возвращает цену с НДС, округлённую до копеек, на языке `sql`. Посмотри в `EXPLAIN (VERBOSE)`, что остаётся от вызова функции в плане.

<details><summary>Решение</summary>

```sql
CREATE FUNCTION tmp_gross(net numeric, vat numeric DEFAULT 0.2)
RETURNS numeric LANGUAGE sql IMMUTABLE
AS $$ SELECT round(net * (1 + vat), 2) $$;

SELECT tmp_gross(100), tmp_gross(100, 0.1);                      -- 120.00, 110.00
EXPLAIN (VERBOSE, COSTS OFF) SELECT tmp_gross(price) FROM products WHERE id = 1;
-- Output: round((price * 1.2), 2)
SELECT price, tmp_gross(price) FROM products WHERE id = 1;       -- 485.00, 582.00
DROP FUNCTION tmp_gross(numeric, numeric);
```
Проверь себя: 120.00 и 110.00; в плане нет вызова `tmp_gross`, а стоит `round((price * 1.2), 2)`: простая скалярная SQL-функция **встраивается** (inlining) в запрос, поэтому планировщик видит выражение и может использовать индексы и статистику. `plpgsql`-функции не встраиваются и для планировщика остаются «чёрным ящиком». Это главная причина писать простые функции на `sql`.
</details>

### 3. Изменчивость функции и индекс по выражению
Создай две `plpgsql`-функции `x * 2`: `tmp_st` (`STABLE`) и `tmp_im` (`IMMUTABLE`). Какую можно использовать в индексе по выражению и будет ли индекс работать в запросе?

<details><summary>Решение</summary>

```sql
CREATE FUNCTION tmp_st(x numeric) RETURNS numeric LANGUAGE plpgsql STABLE
AS $$ BEGIN RETURN x * 2; END $$;
CREATE FUNCTION tmp_im(x numeric) RETURNS numeric LANGUAGE plpgsql IMMUTABLE
AS $$ BEGIN RETURN x * 2; END $$;

CREATE TEMP TABLE pr_c AS SELECT * FROM products;
CREATE INDEX ON pr_c (tmp_st(price));           -- ERROR: functions in index expression must be marked IMMUTABLE
CREATE INDEX pr_c_im ON pr_c (tmp_im(price));
ANALYZE pr_c;

EXPLAIN (COSTS OFF) SELECT * FROM pr_c WHERE tmp_im(price) = 970;   -- Index Scan using pr_c_im
EXPLAIN (COSTS OFF) SELECT * FROM pr_c WHERE tmp_st(price) = 970;   -- Seq Scan

DROP TABLE pr_c; DROP FUNCTION tmp_st(numeric); DROP FUNCTION tmp_im(numeric);
```
Проверь себя: первый `CREATE INDEX` падает с `functions in index expression must be marked IMMUTABLE`, второй запрос читает таблицу последовательно, первый идёт по индексу. `IMMUTABLE` — результат зависит только от аргументов (можно кешировать и класть в индекс), `STABLE` — постоянен в пределах одного запроса (читает таблицы, настройки, `now()`), `VOLATILE` — может меняться при каждом вызове (`random()`, запись). Ложная пометка `IMMUTABLE` ломает индекс молча. Заметь: для **встраиваемой** SQL-функции индекс создаётся и при `STABLE`, потому что проверка идёт уже по её телу, а не по пометке.
</details>

### 4. Функция, возвращающая таблицу
Напиши функцию `tmp_top(cc char(2), n int)`, которая возвращает `n` клиентов страны `cc` с наибольшей суммой заказов без отменённых (`customer_id`, `spent`).

<details><summary>Решение</summary>

```sql
CREATE FUNCTION tmp_top(cc char(2), n int)
RETURNS TABLE (customer_id int, spent numeric) LANGUAGE plpgsql STABLE AS $$
BEGIN
    RETURN QUERY
    SELECT o.customer_id, sum(o.total_amount)
    FROM orders o JOIN customers c ON c.id = o.customer_id
    WHERE c.country_code = cc AND o.status <> 'cancelled'
    GROUP BY o.customer_id
    ORDER BY 2 DESC, 1
    LIMIT n;
END $$;

SELECT * FROM tmp_top('PL', 3);
SELECT * FROM tmp_top('JP', 2);
DROP FUNCTION tmp_top(char, int);
```
Проверь себя: для `PL` — клиенты 37 (709494.89), 86 (583812.64), 60 (570966.78); для `JP` — 28 (892893.48) и 29 (843420.61). Имена выходных столбцов (`customer_id`, `spent`) в `plpgsql` становятся переменными, поэтому в теле их нужно квалифицировать (`o.customer_id`), иначе будет ошибка `column reference is ambiguous`. Метка `STABLE` корректна: функция читает таблицы, но не пишет.
</details>

### 5. Триггер аудита
Заведи копию `tmp_prod(id, name, price)` (10 товаров) и журнал `tmp_price_log`. Напиши триггер, который после изменения цены записывает старую и новую цену. Сначала сделай `UPDATE` цены, затем `UPDATE`, который цену не меняет. Как не вызывать триггер зря?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_prod AS SELECT id, name, price FROM products WHERE id <= 10;
ALTER TABLE tmp_prod ADD PRIMARY KEY (id);
CREATE TABLE tmp_price_log (id serial PRIMARY KEY, product_id int, old_price numeric,
                            new_price numeric, changed_at timestamptz DEFAULT now());

CREATE FUNCTION tmp_log_price() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.price IS DISTINCT FROM OLD.price THEN
        INSERT INTO tmp_price_log(product_id, old_price, new_price) VALUES (OLD.id, OLD.price, NEW.price);
    END IF;
    RETURN NEW;
END $$;
CREATE TRIGGER tmp_trg AFTER UPDATE ON tmp_prod FOR EACH ROW EXECUTE FUNCTION tmp_log_price();

UPDATE tmp_prod SET price = price * 2 WHERE id <= 3;     -- UPDATE 3
UPDATE tmp_prod SET name = name WHERE id <= 3;           -- UPDATE 3, журнал не растёт
SELECT product_id, old_price, new_price FROM tmp_price_log ORDER BY id;

-- вариант без лишних вызовов функции: условие в самом триггере
DROP TRIGGER tmp_trg ON tmp_prod;
CREATE TRIGGER tmp_trg AFTER UPDATE ON tmp_prod FOR EACH ROW
WHEN (OLD.price IS DISTINCT FROM NEW.price) EXECUTE FUNCTION tmp_log_price();
UPDATE tmp_prod SET price = price + 1 WHERE id = 4;
SELECT count(*) FROM tmp_price_log;                      -- 4

DROP TABLE tmp_prod; DROP TABLE tmp_price_log; DROP FUNCTION tmp_log_price();
```
Проверь себя: в журнале три строки: (1, 485.00 → 970.00), (2, 293.70 → 587.40), (3, 499.81 → 999.62); после товара 4 — четыре. `IS DISTINCT FROM` корректно сравнивает с `NULL`, обычное `<>` дало бы `NULL` и пропустило смену `NULL → 5`. `WHEN` в самом триггере не вызывает функцию вообще, что дешевле на массовых обновлениях. В `AFTER`-триггере возвращаемое значение игнорируется.
</details>

### 6. BEFORE-триггер: проверка, нормализация и отмена
На копии `tmp_prod` (10 товаров, как в задаче 5, создай её заново) повесь `BEFORE INSERT OR UPDATE` триггер: цена `<= 0` — ошибка с кодом `23514`, иначе приводи `name` к `initcap`. Затем повесь `BEFORE DELETE`-триггер, который тихо отменяет удаление. Что возвращать из триггера в каждом случае?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_prod AS SELECT id, name, price FROM products WHERE id <= 10;
ALTER TABLE tmp_prod ADD PRIMARY KEY (id);

CREATE FUNCTION tmp_guard() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    IF NEW.price <= 0 THEN
        RAISE EXCEPTION 'price must be positive, got %', NEW.price USING ERRCODE = '23514';
    END IF;
    NEW.name := initcap(NEW.name);
    RETURN NEW;
END $$;
CREATE TRIGGER tmp_guard BEFORE INSERT OR UPDATE ON tmp_prod
FOR EACH ROW EXECUTE FUNCTION tmp_guard();

INSERT INTO tmp_prod VALUES (100, 'hello world', 5);   -- INSERT 0 1, name = 'Hello World'
INSERT INTO tmp_prod VALUES (101, 'bad', 0);           -- ERROR: price must be positive, got 0.00

CREATE FUNCTION tmp_skip() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RETURN NULL; END $$;
CREATE TRIGGER tmp_skip BEFORE DELETE ON tmp_prod FOR EACH ROW EXECUTE FUNCTION tmp_skip();
DELETE FROM tmp_prod WHERE id = 100;                   -- DELETE 0
SELECT count(*) FROM tmp_prod WHERE id = 100;          -- 1
```
Проверь себя: имя стало `Hello World`; вторая вставка отклонена с текстом `price must be positive, got 0.00`; `DELETE 0`, строка осталась. Уборка: `DROP TABLE tmp_prod; DROP FUNCTION tmp_guard(); DROP FUNCTION tmp_skip();`. `BEFORE ROW` триггер возвращает строку, которая будет записана (можно изменить `NEW`); `RETURN NULL` пропускает операцию для этой строки без ошибки. Для `DELETE` без изменения возвращай `OLD`, не `NEW` (он там `NULL`).
</details>

### 7. Поддержка суммы заказа триггером
На копиях `tmp_o(id, total_amount)` (заказы 1–3) и `tmp_i(id, order_id, quantity, unit_price)` (их позиции) напиши триггер, который пересчитывает `total_amount` при любой вставке, изменении и удалении позиции. Проверь на вставке позиции 2 × 10.00 в заказ 1, смене количества на 5 и удалении всех позиций заказа 2.

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_o AS SELECT id, total_amount FROM orders WHERE id <= 3;
ALTER TABLE tmp_o ADD PRIMARY KEY (id);
CREATE TABLE tmp_i AS SELECT id, order_id, quantity, unit_price FROM order_items WHERE order_id <= 3;

CREATE FUNCTION tmp_recalc() RETURNS trigger LANGUAGE plpgsql AS $$
DECLARE oid int := COALESCE(NEW.order_id, OLD.order_id);
BEGIN
    UPDATE tmp_o
    SET total_amount = COALESCE((SELECT sum(quantity * unit_price) FROM tmp_i WHERE order_id = oid), 0)
    WHERE id = oid;
    RETURN NULL;
END $$;
CREATE TRIGGER tmp_recalc AFTER INSERT OR UPDATE OR DELETE ON tmp_i
FOR EACH ROW EXECUTE FUNCTION tmp_recalc();

INSERT INTO tmp_i VALUES (999001, 1, 2, 10.00);
UPDATE tmp_i SET quantity = 5 WHERE id = 999001;
SELECT * FROM tmp_o WHERE id = 1;     -- 3162.16
DELETE FROM tmp_i WHERE order_id = 2; -- DELETE 2
SELECT * FROM tmp_o WHERE id = 2;     -- 0.00

DROP TABLE tmp_o; DROP TABLE tmp_i; DROP FUNCTION tmp_recalc();
```
Проверь себя: исходные суммы заказов 1, 2, 3: 3112.16, 107.29, 3085.99; после вставки (2 × 10) и смены количества на 5 заказ 1 стоит 3162.16 (3112.16 + 50); после удаления позиций заказ 2 стоит 0.00. `COALESCE(NEW.order_id, OLD.order_id)` покрывает `DELETE` (там `NEW` пуст). Пересчёт «суммой по всем позициям» устойчивее прибавления разницы, но дорог для заказов с тысячами позиций, а на параллельных транзакциях без блокировки строки заказа возможны гонки (две транзакции пересчитывают одновременно): в боевой системе добавляют `SELECT ... FOR UPDATE` или вообще не хранят денормализованную сумму.
</details>

### 8. Триггер уровня оператора и transition tables
Таблица `tmp_stat(id, v)` и журнал `tmp_stat_log(n_changed, sum_new)`. Нужно записывать одну строку в журнал на **каждый оператор** `INSERT` (число вставленных строк и сумма `v`), а не на каждую строку.

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_stat (id int PRIMARY KEY, v int);
CREATE TABLE tmp_stat_log (n_changed int, sum_new int);

CREATE FUNCTION tmp_stmt() RETURNS trigger LANGUAGE plpgsql AS $$
BEGIN
    INSERT INTO tmp_stat_log SELECT count(*), sum(v) FROM newtab;
    RETURN NULL;
END $$;
CREATE TRIGGER tmp_stmt AFTER INSERT ON tmp_stat
REFERENCING NEW TABLE AS newtab
FOR EACH STATEMENT EXECUTE FUNCTION tmp_stmt();

INSERT INTO tmp_stat SELECT g, g FROM generate_series(1, 1000) g;       -- INSERT 0 1000
INSERT INTO tmp_stat SELECT g, g FROM generate_series(1001, 1010) g;    -- INSERT 0 10
SELECT * FROM tmp_stat_log;

DROP TABLE tmp_stat; DROP TABLE tmp_stat_log; DROP FUNCTION tmp_stmt();
```
Проверь себя: две строки журнала: (1000, 500500) и (10, 10055). `FOR EACH STATEMENT` срабатывает один раз на оператор, а `REFERENCING NEW TABLE AS newtab` даёт функции все вставленные строки как временную таблицу. Это на порядки быстрее построчного триггера на массовых загрузках (1000 вызовов функции против одного).
</details>

### 9. Материализованное представление
Построй `tmp_mv` с числом и выручкой заказов по (месяц, статус). Вставь новый заказ в транзакции и проверь, что `tmp_mv` его не видит. Обнови представление `REFRESH ... CONCURRENTLY`. Что нужно для режима `CONCURRENTLY`?

<details><summary>Решение</summary>

```sql
CREATE MATERIALIZED VIEW tmp_mv AS
SELECT date_trunc('month', created_at)::date AS m, status, count(*) AS n, sum(total_amount) AS rev
FROM orders GROUP BY 1, 2;
SELECT count(*) FROM tmp_mv;                                       -- 180
SELECT n FROM tmp_mv WHERE m = '2024-01-01' AND status = 'paid';   -- 3604

INSERT INTO orders VALUES (2000001, 1, 'paid', '2024-01-15', NULL, 10);
SELECT n FROM tmp_mv WHERE m = '2024-01-01' AND status = 'paid';   -- 3604 (устарело; в самой orders уже 3605)

REFRESH MATERIALIZED VIEW CONCURRENTLY tmp_mv;
-- ERROR: cannot refresh materialized view "public.tmp_mv" concurrently
-- HINT:  Create a unique index with no WHERE clause on one or more columns of the materialized view.

CREATE UNIQUE INDEX ON tmp_mv (m, status);
REFRESH MATERIALIZED VIEW CONCURRENTLY tmp_mv;
SELECT n FROM tmp_mv WHERE m = '2024-01-01' AND status = 'paid';   -- 3605

DELETE FROM orders WHERE id = 2000001;                             -- вернуть как было
REFRESH MATERIALIZED VIEW tmp_mv;
DROP MATERIALIZED VIEW tmp_mv;
```
Проверь себя: 180 строк (36 месяцев × 5 статусов); до обновления 3604, после 3605. Материализованное представление хранит результат и устаревает до `REFRESH`. Обычный `REFRESH` блокирует чтение на время пересчёта; `CONCURRENTLY` строит новую версию рядом и применяет разницу, читатели не блокируются, но нужен уникальный индекс без `WHERE` и пересчёт медленнее. Автоматического обновления нет: его запускают планировщиком (cron, `pg_cron`). Пример меняет `orders`: проверь, что `DELETE` в конце отработал (`SELECT count(*) FROM orders` равно 1000000).
</details>

### 10. Процедура с коммитами по пачкам
Нужно «архивировать» (поставить статус `archived`) все доставленные заказы из копии `tmp_big` (первые 50000 заказов), коммитя по 5000 строк, чтобы не держать длинную транзакцию. Почему здесь процедура, а не функция? Что будет, если вызвать её внутри `BEGIN`?

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_big AS SELECT id, status, total_amount FROM orders WHERE id <= 50000;
ALTER TABLE tmp_big ADD PRIMARY KEY (id);

CREATE PROCEDURE tmp_archive(batch int) LANGUAGE plpgsql AS $$
DECLARE n int; total int := 0; rounds int := 0;
BEGIN
    LOOP
        UPDATE tmp_big SET status = 'archived'
        WHERE id IN (SELECT id FROM tmp_big WHERE status = 'delivered' ORDER BY id LIMIT batch);
        GET DIAGNOSTICS n = ROW_COUNT;
        EXIT WHEN n = 0;
        total := total + n;  rounds := rounds + 1;
        COMMIT;
    END LOOP;
    RAISE NOTICE 'archived % rows in % batches', total, rounds;
END $$;

SELECT count(*) FROM tmp_big WHERE status = 'delivered';     -- 25035
CALL tmp_archive(5000);                                      -- NOTICE: archived 25035 rows in 6 batches
UPDATE tmp_big SET status = 'delivered' WHERE status = 'archived';
BEGIN;
CALL tmp_archive(5000);   -- ERROR: invalid transaction termination
ROLLBACK;

DROP PROCEDURE tmp_archive(int); DROP TABLE tmp_big;
```
Проверь себя: 25035 строк за 6 пачек (5 по 5000 и одна по 35); внутри `BEGIN` вызов падает с `invalid transaction termination`. Управлять транзакциями (`COMMIT`/`ROLLBACK`) могут только процедуры (`CALL`, PostgreSQL 11+), функция выполняется внутри транзакции вызывающего запроса. Пачки не дают держать блокировки и раздувать журнал на миллионах строк; процедуру нужно вызывать вне явного блока транзакции.
</details>
