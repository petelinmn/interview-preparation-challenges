# Ограничения и DDL

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

**Правила безопасности.** Эти задачи создают объекты. Выполняй их в одном сеансе `psql` на временных таблицах (`CREATE TEMP TABLE`): они исчезают вместе с сеансом, и `shop` остаётся прежним. Исключения помечены в задаче (`tmp_mig`, расширение `btree_gist`): после них есть строка с `DROP`. Текст ошибок приведён из PostgreSQL 17.

### 1. CHECK, NOT NULL, DEFAULT
Создай временную таблицу `acc(id int PK, balance numeric(12,2) NOT NULL DEFAULT 0 CHECK (balance >= 0), status text NOT NULL DEFAULT 'open')` с ограничением на `status` из трёх значений (`open`, `frozen`, `closed`). Вставь строку с одним `id`, затем четыре плохие: отрицательный баланс, статус `deleted`, `NULL` в балансе, повтор `id`. Что вернёт каждая? И пропустит ли `CHECK (x > 0)` значение `NULL`?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE acc (
    id      int PRIMARY KEY,
    balance numeric(12,2) NOT NULL DEFAULT 0 CHECK (balance >= 0),
    status  text NOT NULL DEFAULT 'open'
            CONSTRAINT acc_status_chk CHECK (status IN ('open','frozen','closed'))
);
INSERT INTO acc(id) VALUES (1);                 -- ok: balance = 0.00, status = open
INSERT INTO acc VALUES (2, -5, 'open');         -- violates check constraint "acc_balance_check"
INSERT INTO acc VALUES (3, 10, 'deleted');      -- violates check constraint "acc_status_chk"
INSERT INTO acc VALUES (4, NULL, 'open');       -- null value ... violates not-null constraint
INSERT INTO acc VALUES (1, 10, 'open');         -- duplicate key ... "acc_pkey"

CREATE TEMP TABLE t1 (x int CHECK (x > 0));
INSERT INTO t1 VALUES (NULL);                   -- INSERT 0 1
```
Проверь себя: в `acc` осталась одна строка `(1, 0.00, open)`. Безымянному `CHECK` Postgres даёт имя `<таблица>_<столбец>_check`; имя лучше задавать самому (`CONSTRAINT ...`), оно попадает в сообщение об ошибке. `CHECK` отвергает только строки, где условие `FALSE`; `NULL` даёт `UNKNOWN` и проходит, поэтому «значение обязательно» требует `NOT NULL` отдельно.
</details>

### 2. ON DELETE: CASCADE, SET NULL, RESTRICT
Создай таблицу `par(id)` и три дочерние с внешним ключом на неё: `ON DELETE CASCADE`, `ON DELETE SET NULL`, `ON DELETE RESTRICT`. Удали родителя в каждом случае. Что произойдёт с детьми? Чем `RESTRICT` отличается от поведения по умолчанию (`NO ACTION`)?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE par (id int PRIMARY KEY);
CREATE TEMP TABLE c_cascade  (id int PRIMARY KEY, p int REFERENCES par(id) ON DELETE CASCADE);
CREATE TEMP TABLE c_setnull  (id int PRIMARY KEY, p int REFERENCES par(id) ON DELETE SET NULL);
CREATE TEMP TABLE c_restrict (id int PRIMARY KEY, p int REFERENCES par(id) ON DELETE RESTRICT);
INSERT INTO par VALUES (1),(2),(3);
INSERT INTO c_cascade VALUES (1,1),(2,1);
INSERT INTO c_setnull VALUES (1,2),(2,2);
INSERT INTO c_restrict VALUES (1,3);

DELETE FROM par WHERE id = 1;   -- DELETE 1, обе строки c_cascade удалены
DELETE FROM par WHERE id = 2;   -- DELETE 1, в c_setnull у обеих строк p = NULL
DELETE FROM par WHERE id = 3;   -- ERROR: ... "c_restrict_p_fkey" on table "c_restrict"
                                -- DETAIL: Key (id)=(3) is still referenced from table "c_restrict".
```
Проверь себя: `c_cascade` пуста, в `c_setnull` две строки с `p IS NULL`, удаление родителя 3 отклонено. `NO ACTION` и `RESTRICT` оба запрещают удаление; различие проявляется только у отложенных ограничений (`DEFERRABLE`, см. задачу 7): `NO ACTION` можно проверять в конце транзакции, `RESTRICT` проверяется сразу. `CASCADE` опасен в цепочках (одно удаление сносит дерево), `SET NULL` требует столбца без `NOT NULL`.
</details>

### 3. Уникальность: частичный индекс и NULL
Нужно, чтобы у клиента был не больше чем один основной адрес (`is_primary`), а неосновных могло быть сколько угодно. Как это выразить ограничением? Что делает `UNIQUE (a, b)` со строками, где `b IS NULL`, и как это изменить?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE addr (id serial PRIMARY KEY, customer_id int, line text,
                        is_primary boolean NOT NULL DEFAULT false);
CREATE UNIQUE INDEX one_primary ON addr (customer_id) WHERE is_primary;

INSERT INTO addr(customer_id, line, is_primary)
VALUES (1,'a',true), (1,'b',false), (1,'c',false), (2,'d',true);     -- INSERT 0 4
INSERT INTO addr(customer_id, line, is_primary) VALUES (1,'e',true); -- duplicate key ... "one_primary"

-- сменить основной адрес: сначала снять флаг, потом поставить
BEGIN;
UPDATE addr SET is_primary = false WHERE customer_id = 1 AND is_primary;
UPDATE addr SET is_primary = true  WHERE id = 2;
COMMIT;

CREATE TEMP TABLE u (a int, b int, UNIQUE (a, b));
INSERT INTO u VALUES (1, NULL), (1, NULL);                            -- INSERT 0 2
CREATE TEMP TABLE u2 (a int, b int, UNIQUE NULLS NOT DISTINCT (a, b));
INSERT INTO u2 VALUES (1, NULL);
INSERT INTO u2 VALUES (1, NULL);                                      -- duplicate key ... "u2_a_b_key"
```
Проверь себя: после смены основной адрес клиента 1 — строка 2, у клиента 2 основной остаётся строка 4. Частичный уникальный индекс `... WHERE is_primary` уникален только среди строк с истинным условием. В `UNIQUE (a, b)` строки с `NULL` считаются различными, поэтому дубль `(1, NULL)` проходит; `NULLS NOT DISTINCT` (PostgreSQL 15+) ведёт себя как «`NULL` равен `NULL`». Смену флага делай двумя `UPDATE`: один `UPDATE ... SET is_primary = (id = 2)` ломается или нет в зависимости от порядка обхода строк, ведь индекс проверяется построчно.
</details>

### 4. Вычисляемый столбец
Добавь в таблицу позиций столбец `line_total = qty * price`, который СУБД поддерживает сама. Можно ли записать в него значение вручную? Пересчитывается ли он при `UPDATE qty`?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE li (id int, qty int NOT NULL, price numeric(10,2) NOT NULL,
                      line_total numeric(12,2) GENERATED ALWAYS AS (qty * price) STORED);
INSERT INTO li(id, qty, price) VALUES (1, 3, 9.99);                 -- line_total = 29.97
INSERT INTO li(id, qty, price, line_total) VALUES (2, 1, 1, 5);     -- ERROR: cannot insert a non-DEFAULT value into column "line_total"
UPDATE li SET qty = 4;                                              -- line_total = 39.96
```
Проверь себя: после `UPDATE` у строки 1 `line_total = 39.96` (4 × 9.99), прямой `INSERT` в столбец отклонён: `Column "line_total" is a generated column`. Значение хранится на диске (`STORED`), в PostgreSQL 17 виртуальных (`VIRTUAL`) генерируемых столбцов нет. Выражение обязано быть `IMMUTABLE` и ссылаться только на столбцы своей строки.
</details>

### 5. Дыры в идентификаторах
В таблице `ident(id int GENERATED ALWAYS AS IDENTITY, v text UNIQUE)` вставь `'a'`, `'b'`, потом `'c'` в откатываемой транзакции, потом `'a'` с `ON CONFLICT DO NOTHING`, потом `'d'`. Какой `id` получит `'d'`? Что случится при ручной вставке `id = 100`?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE ident (id int GENERATED ALWAYS AS IDENTITY PRIMARY KEY, v text UNIQUE);
INSERT INTO ident(v) VALUES ('a'), ('b');                       -- id 1, 2
BEGIN; INSERT INTO ident(v) VALUES ('c'); ROLLBACK;             -- номер 3 сгорел
INSERT INTO ident(v) VALUES ('a') ON CONFLICT DO NOTHING;       -- INSERT 0 0, номер 4 сгорел
INSERT INTO ident(v) VALUES ('d');                              -- id = 5

INSERT INTO ident(id, v) VALUES (100, 'x');                     -- ERROR ... GENERATED ALWAYS
INSERT INTO ident(id, v) OVERRIDING SYSTEM VALUE VALUES (100, 'x');   -- ok
INSERT INTO ident(v) VALUES ('y');                              -- id = 6
```
Проверь себя: идентификаторы 1, 2, 5; `'y'` получает 6, а не 101. Последовательность не откатывается и берёт номер даже для конфликтной вставки, поэтому дыры в `id` нормальны, непрерывную нумерацию (номера счетов) на `serial`/`identity` не строят. Ручная вставка не двигает последовательность: после загрузки данных с явными `id` вызови `setval` по `max(id)`, иначе жди конфликта с первичным ключом.
</details>

### 6. enum и domain
Создай `ENUM ('new','paid')` и сравни значения. Вставь новое значение между ними. Что будет при неизвестной строке? Чем `DOMAIN` с `CHECK` отличается от `ENUM`?

<details><summary>Решение</summary>

```sql
CREATE TYPE tmp_status AS ENUM ('new', 'paid');
SELECT 'paid'::tmp_status > 'new'::tmp_status;                 -- t (порядок как при объявлении)
ALTER TYPE tmp_status ADD VALUE 'shipped' BEFORE 'paid';
SELECT enum_range(NULL::tmp_status);                           -- {new,shipped,paid}
SELECT 'x'::tmp_status;                                        -- ERROR: invalid input value for enum tmp_status: "x"
DROP TYPE tmp_status;

CREATE DOMAIN tmp_pos AS numeric CHECK (VALUE > 0);
SELECT (-1)::tmp_pos;                                          -- ERROR: value for domain tmp_pos violates check constraint "tmp_pos_check"
DROP DOMAIN tmp_pos;
```
Проверь себя: `t`, `{new,shipped,paid}`, затем две ошибки. Значения `ENUM` упорядочены и занимают 4 байта, добавить значение можно, но удалить и переименовать нельзя (кроме `RENAME VALUE`), поэтому для часто меняющихся списков берут справочник с внешним ключом или `text` с `CHECK`. `DOMAIN` — тип-обёртка над существующим с общим `CHECK`, `DEFAULT` и `NOT NULL`: подходит для «положительная сумма», «e-mail».
</details>

### 7. Отложенное ограничение
У дочерней таблицы внешний ключ на родителя, а родитель ссылается на ребёнка (циклическая связь). Как вставить обе строки в одной транзакции? Когда сработает ошибка, если ключ нарушен?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE parent (id int PRIMARY KEY, best_child int);
CREATE TEMP TABLE child  (id int PRIMARY KEY,
                          parent_id int NOT NULL REFERENCES parent(id) DEFERRABLE INITIALLY IMMEDIATE);

INSERT INTO child VALUES (1, 10);        -- ERROR: Key (parent_id)=(10) is not present in table "parent"

BEGIN;
SET CONSTRAINTS ALL DEFERRED;
INSERT INTO child  VALUES (1, 10);       -- пока нарушает ключ, но проверка отложена
INSERT INTO parent VALUES (10, 1);
COMMIT;                                  -- ключ выполнен, коммит успешен

BEGIN;
SET CONSTRAINTS ALL DEFERRED;
INSERT INTO child VALUES (2, 99);        -- родителя 99 нет
COMMIT;                                  -- ERROR: ... Key (parent_id)=(99) is not present in table "parent"
SELECT count(*) FROM child;              -- 1
```
Проверь себя: `child` содержит одну строку `(1, 10)`; вторая транзакция откатилась на `COMMIT`. Отложенное ограничение проверяется в конце транзакции, поэтому порядок вставки неважен. Ограничения `DEFERRABLE` дороже обычных и годятся для циклов, обмена значений уникального ключа и массовых загрузок; по умолчанию делай обычный `NOT DEFERRABLE`.
</details>

### 8. Безопасное добавление внешнего ключа (NOT VALID)
Нужно добавить внешний ключ на большую живую таблицу, не блокируя запись надолго. Создай копии `o_c(id)` (заказы 1–1000) и `p_c(id, order_id)` (платежи заказов до 2000 плюс две строки с несуществующими заказами 777777 и 888888). Добавь ключ как `NOT VALID`, проверь, что новые строки уже контролируются, найди сирот, удали их и подтверди ключ.

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE o_c AS SELECT id FROM orders WHERE id <= 1000;
ALTER TABLE o_c ADD PRIMARY KEY (id);
CREATE TEMP TABLE p_c AS SELECT id, order_id FROM payments WHERE order_id <= 2000;   -- 1743 строки
INSERT INTO p_c VALUES (-1, 777777), (-2, 888888);                                    -- всего 1745

ALTER TABLE p_c ADD CONSTRAINT p_c_fk FOREIGN KEY (order_id) REFERENCES o_c(id) NOT VALID;
SELECT convalidated FROM pg_constraint WHERE conname = 'p_c_fk';                      -- f

INSERT INTO p_c VALUES (-3, 999999);   -- ERROR: ... "p_c_fk" ... not present in table "o_c"  (новые строки проверяются)
ALTER TABLE p_c VALIDATE CONSTRAINT p_c_fk;   -- ERROR: Key (order_id)=(1101) is not present ... (старые сироты мешают)

SELECT count(*) FROM p_c p WHERE NOT EXISTS (SELECT 1 FROM o_c o WHERE o.id = p.order_id);   -- 871
DELETE FROM p_c p WHERE NOT EXISTS (SELECT 1 FROM o_c o WHERE o.id = p.order_id);            -- DELETE 871
ALTER TABLE p_c VALIDATE CONSTRAINT p_c_fk;
SELECT convalidated FROM pg_constraint WHERE conname = 'p_c_fk';                             -- t
```
Проверь себя: 871 сирота (платежи заказов 1001–2000 и две добавленные строки), `convalidated`: `f`, затем `t`. `ADD CONSTRAINT ... NOT VALID` берёт короткую блокировку и не сканирует таблицу; `VALIDATE CONSTRAINT` сканирует её под более слабой блокировкой `SHARE UPDATE EXCLUSIVE`, параллельная запись не стоит. Тот же приём работает для `CHECK`. Обычный `ADD FOREIGN KEY` на большой таблице держит блокировку на всё время проверки.
</details>

### 9. Запрет пересечений (EXCLUDE)
Бронирование комнат: одна комната не может быть занята двумя пересекающимися интервалами. Выразить это ограничением, а не триггером.

<details><summary>Решение</summary>

```sql
CREATE EXTENSION IF NOT EXISTS btree_gist;
CREATE TEMP TABLE booking (
    id     serial PRIMARY KEY,
    room   int NOT NULL,
    during tstzrange NOT NULL,
    EXCLUDE USING gist (room WITH =, during WITH &&)
);
INSERT INTO booking(room, during) VALUES (1, '[2025-01-01 10:00, 2025-01-01 12:00)');   -- ok
INSERT INTO booking(room, during) VALUES (1, '[2025-01-01 12:00, 2025-01-01 13:00)');   -- ok: стык не пересечение
INSERT INTO booking(room, during) VALUES (1, '[2025-01-01 11:30, 2025-01-01 12:30)');   -- ERROR: conflicting key value violates exclusion constraint "booking_room_during_excl"
INSERT INTO booking(room, during) VALUES (2, '[2025-01-01 11:30, 2025-01-01 12:30)');   -- ok: другая комната
```
Проверь себя: в комнате 1 две брони, в комнате 2 одна. `&&` — «диапазоны пересекаются»; полуоткрытые интервалы `[ )` позволяют ставить бронь встык. Равенство по `room` в GiST-индексе требует расширения `btree_gist` (оставь его или удали: `DROP EXTENSION btree_gist`). Ограничение проверяется на уровне СУБД и защищает от гонок, чего проверка в приложении не даёт.
</details>

### 10. Добавить столбец без простоя
Создай копию `tmp_mig` из 200000 заказов и сравни, какие `ALTER TABLE` перезаписывают файл таблицы (меняют `pg_relation_filenode`), а какие нет: `ADD COLUMN ... DEFAULT false`, `ADD COLUMN ... DEFAULT random()`, смена типа `int` на `bigint`.

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_mig AS SELECT id, customer_id FROM orders WHERE id <= 200000;
SELECT pg_relation_filenode('tmp_mig') AS f1 \gset

ALTER TABLE tmp_mig ADD COLUMN flag boolean NOT NULL DEFAULT false;
SELECT pg_relation_filenode('tmp_mig') = :f1;      -- t: файл тот же, строки не переписаны

ALTER TABLE tmp_mig ADD COLUMN r double precision NOT NULL DEFAULT random();
SELECT pg_relation_filenode('tmp_mig') = :f1;      -- f: volatile-значение, таблица переписана

SELECT pg_relation_filenode('tmp_mig') AS f2 \gset
ALTER TABLE tmp_mig ALTER COLUMN customer_id TYPE bigint;
SELECT pg_relation_filenode('tmp_mig') = :f2;      -- f: смена типа переписывает таблицу

DROP TABLE tmp_mig;
```
Проверь себя: `t`, `f`, `f`. Начиная с PostgreSQL 11 `ADD COLUMN ... DEFAULT <константа>` мгновенный (в `\timing` ~3.5 мс на 200000 строк): значение хранится в каталоге, а не в строках. Переписывание таблицы берёт `ACCESS EXCLUSIVE` и блокирует всё на время работы, на миллиардах строк это часы простоя. Безопасный путь для типа или `volatile`-значения: добавить nullable-столбец, заполнить пачками, поставить `NOT NULL` через `CHECK ... NOT VALID` + `VALIDATE`, затем переключить код.
</details>
