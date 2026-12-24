# Типы индексов и поиск

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

**Правила безопасности.** Индексы строятся на временных копиях (`CREATE TEMP TABLE ...`), которые исчезают с сеансом: `shop` остаётся прежним. Две вещи остаются в базе после сеанса: расширения `pg_trgm` (задача 4) и `btree_gist` (см. [11-constraints-ddl.md](11-constraints-ddl.md)); убери их `DROP EXTENSION ...`, если не нужны. В задачах 5 и 7 копии большие (миллион строк), они обычные и удаляются явным `DROP TABLE`. Размеры индексов и планы зависят от версии и платформы; ориентируйся на порядок величин. База создана с локалью `en_US.utf8`: это важно для задачи 2.

### 1. Индекс по выражению
Найди клиента по `lower(full_name) = 'customer 4242'`. Почему индекс по `full_name` не поможет и что нужно?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE cu AS SELECT id, email, full_name, city FROM customers;
ANALYZE cu;

EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF, SUMMARY OFF)
SELECT * FROM cu WHERE lower(full_name) = 'customer 4242';
-- Seq Scan on cu, Rows Removed by Filter: 99999

CREATE INDEX cu_lower ON cu (lower(full_name));
ANALYZE cu;
EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF, SUMMARY OFF)
SELECT * FROM cu WHERE lower(full_name) = 'customer 4242';
-- Index Scan using cu_lower on cu (actual rows=1)
```
Проверь себя: до индекса `Seq Scan` отбрасывает 99999 строк, после — `Index Scan using cu_lower`, размер индекса около 3 МБ. Индекс по `full_name` не используется для `lower(full_name)`: планировщик сопоставляет выражение в запросе с выражением в индексе дословно. Запрос должен содержать то же выражение, что в индексе. Альтернатива — столбец `citext` или генерируемый столбец с индексом.
</details>

### 2. Префиксный LIKE и text_pattern_ops
Найди клиентов, у которых `email LIKE 'user4242@%'`. Есть обычный индекс по `email`. Используется ли он? Что изменится после индекса с `text_pattern_ops`? Помогает ли он для `LIKE '%4242@%'`?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE cu AS SELECT id, email FROM customers;
CREATE INDEX cu_email ON cu (email);
ANALYZE cu;

EXPLAIN (COSTS OFF) SELECT * FROM cu WHERE email LIKE 'user4242@%';      -- Seq Scan
EXPLAIN (COSTS OFF) SELECT * FROM cu WHERE email = 'user4242@example.com';   -- Index Scan using cu_email

CREATE INDEX cu_email_pat ON cu (email text_pattern_ops);
ANALYZE cu;
EXPLAIN (COSTS OFF) SELECT * FROM cu WHERE email LIKE 'user4242@%';
-- Index Scan using cu_email_pat
--   Index Cond: ((email ~>=~ 'user4242@') AND (email ~<~ 'user4242A'))
EXPLAIN (COSTS OFF) SELECT * FROM cu WHERE email LIKE '%4242@%';         -- Seq Scan

SELECT count(*) FROM cu WHERE email LIKE 'user424%';                              -- 111
SELECT count(*) FROM cu WHERE email >= 'user424' AND email < 'user425';           -- 111
```
Проверь себя: первый запрос — `Seq Scan`, `=` идёт по обычному индексу, после `text_pattern_ops` префиксный `LIKE` превращается в диапазон `~>=~ ... ~<~`, а `LIKE '%4242@%'` остаётся `Seq Scan`. Обычный индекс упорядочен по правилам локали (`en_US.utf8`), а префиксный поиск требует побайтового порядка; `text_pattern_ops` даёт его. В базе с локалью `C` обычного индекса хватило бы. Диапазон `>= ... AND < ...` тоже работает с обычным индексом (111 строк), но в разных локалях ответы могут расходиться; для суффиксов и подстрок нужен триграммный индекс (следующая задача).
</details>

### 3. GIN по массиву
В копии `pt` у каждого товара массив тегов (`tags text[]`). Сколько товаров имеют оба тега `eco` и `red`? Какие операторы использует GIN, а какие нет?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE pt AS
SELECT id, name,
       ARRAY[(ARRAY['new','sale','eco','premium','gift'])[1 + id % 5],
             (ARRAY['red','green','blue','black','white'])[1 + (id / 5) % 5],
             CASE WHEN id % 7 = 0 THEN 'rare' END]::text[] AS tags
FROM products;
UPDATE pt SET tags = array_remove(tags, NULL);

SELECT count(*) FROM pt WHERE tags @> ARRAY['eco','red'];         -- 400   (содержит все)
SELECT count(*) FROM pt WHERE tags && ARRAY['rare','gift'];       -- 3142  (пересекается)
SELECT count(*) FROM pt WHERE 'rare' = ANY(tags);                 -- 1428

CREATE INDEX pt_gin ON pt USING gin (tags);
ANALYZE pt;
EXPLAIN (COSTS OFF) SELECT * FROM pt WHERE tags @> ARRAY['eco','red'];
-- Bitmap Heap Scan on pt -> Bitmap Index Scan on pt_gin
EXPLAIN (COSTS OFF) SELECT * FROM pt WHERE 'rare' = ANY(tags);
-- Seq Scan on pt
```
Проверь себя: 400, 3142, 1428; запрос с `@>` идёт через `Bitmap Index Scan on pt_gin`, а `'rare' = ANY(tags)` остаётся `Seq Scan`. GIN поддерживает операторы `@>` (содержит), `<@`, `&&` (пересекается), `=`, а `= ANY(...)` для него невидим: переписывай как `tags @> ARRAY['rare']`. GIN хранит «значение → список строк», быстро ищет, но медленно обновляется; те же операторы работают и для `jsonb` (`@>`, `?`).
</details>

### 4. Подстрока и триграммы
Найди клиентов по `email LIKE '%r4242@%'`. Построй индекс, который ускорит такой поиск, и проверь, что он работает и для `ILIKE`.

<details><summary>Решение</summary>

```sql
CREATE EXTENSION IF NOT EXISTS pg_trgm;
CREATE TEMP TABLE cu AS SELECT id, email FROM customers;
ANALYZE cu;
EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF, SUMMARY OFF)
SELECT count(*) FROM cu WHERE email LIKE '%r4242@%';
-- Seq Scan, Rows Removed by Filter: 99999

CREATE INDEX cu_trgm ON cu USING gin (email gin_trgm_ops);
ANALYZE cu;
EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF, SUMMARY OFF)
SELECT count(*) FROM cu WHERE email LIKE '%r4242@%';
-- Bitmap Heap Scan on cu -> Bitmap Index Scan on cu_trgm   (Heap Blocks: exact=1)

SELECT count(*) FROM cu WHERE email LIKE  '%r4242@%';   -- 1
SELECT count(*) FROM cu WHERE email ILIKE '%R42%';      -- 1111
SELECT email FROM cu ORDER BY similarity(email, 'user4243@exampel.com') DESC, id LIMIT 3;
-- user4243@example.com, user42243@example.com, user42430@example.com
SELECT pg_size_pretty(pg_relation_size('cu_trgm')), pg_size_pretty(pg_relation_size('cu'));  -- 3496 kB, 8192 kB
```
Проверь себя: до индекса — `Seq Scan` с отбросом 99999 строк, после — `Bitmap Index Scan on cu_trgm`, читается один блок таблицы; результат 1, `ILIKE '%R42%'` находит 1111 строк, опечатанный адрес `user4243@exampel.com` ближайшим к `user4243@example.com`. Индекс `gin_trgm_ops` разбивает строку на триграммы и ищет пересечения: ускоряет `LIKE '%x%'`, `ILIKE`, `~` (регулярные выражения) и нечёткий поиск `%`/`similarity`. Размер индекса сопоставим с таблицей, строки короче 3 символов он не ускоряет. `pg_trgm` — расширение, которое остаётся в базе: `DROP EXTENSION pg_trgm`.
</details>

### 5. Полнотекстовый поиск
В таблице `docs` 100000 коротких текстов вида «refund delayed for the customers order 10». Найди документы со словами `refund` и `delayed`, с `refund` но без `delayed`, сделай поиск «по префиксу» и подсвети совпадения. Как построить индекс и почему важно, чтобы запрос содержал то же выражение?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE docs AS
SELECT g AS id,
       (ARRAY['delivery','payment','refund','warranty','shipping','invoice','discount','support'])[1 + g % 8] || ' ' ||
       (ARRAY['delayed','failed','confirmed','cancelled','pending'])[1 + g % 5]
       || ' for the customers order ' || g AS body
FROM generate_series(1, 100000) g;
ALTER TABLE docs ADD COLUMN tsv tsvector
    GENERATED ALWAYS AS (to_tsvector('english', body)) STORED;
CREATE INDEX docs_tsv ON docs USING gin (tsv);
ANALYZE docs;

SELECT count(*) FROM docs WHERE tsv @@ to_tsquery('english', 'refund & delayed');    -- 2500
SELECT count(*) FROM docs WHERE tsv @@ to_tsquery('english', 'refund | warranty');   -- 25000
SELECT count(*) FROM docs WHERE tsv @@ to_tsquery('english', 'refund & !delayed');   -- 10000
SELECT count(*) FROM docs WHERE tsv @@ websearch_to_tsquery('english', 'delivery delayed -refund');  -- 2500
SELECT count(*) FROM docs WHERE tsv @@ to_tsquery('english', 'delay:*');             -- 20000
SELECT count(*) FROM docs WHERE tsv @@ to_tsquery('english', 'delays');              -- 20000

SELECT to_tsvector('english', 'The customers were delayed for 2 orders');
-- '2':6 'custom':2 'delay':4 'order':7
SELECT id, ts_headline('english', body, to_tsquery('english', 'refund & delayed'))
FROM docs WHERE tsv @@ to_tsquery('english', 'refund & delayed') ORDER BY id LIMIT 1;
-- 10 | <b>refund</b> <b>delayed</b> for the customers order 10

EXPLAIN (COSTS OFF) SELECT id FROM docs WHERE tsv @@ to_tsquery('english', 'refund & delayed');
-- Bitmap Heap Scan -> Bitmap Index Scan on docs_tsv
EXPLAIN (COSTS OFF) SELECT id FROM docs WHERE to_tsvector('english', body) @@ to_tsquery('english', 'refund & delayed');
-- Seq Scan: индекс по tsv не подходит к выражению
```
Проверь себя: 2500, 25000, 10000, 2500, 20000, 20000. Слова приводятся к основе: `delayed`, `delays` и `delay:*` найдут одно и то же (20000 документов), а стоп-слова (`the`, `for`, `were`) отбрасываются. Конфигурация (`'english'`) обязана совпадать в индексе и запросе; вариант `'simple'` не делает морфологии и сохраняет стоп-слова. Хранить `tsvector` в генерируемом столбце проще и быстрее, чем индекс по выражению `to_tsvector(...)`: запрос тогда должен повторять выражение дословно (последний `EXPLAIN` без индекса). `websearch_to_tsquery` принимает пользовательский ввод в стиле поисковика (`-слово`, `"фраза"`), `to_tsquery` строг к синтаксису.
</details>

### 6. Hash против B-tree
В таблице `h` 500000 строк с токеном `md5(id::text)`. Сравни размеры B-tree и hash индексов по токену, найди запросом `tok = md5('777')`. Что hash индекс не умеет?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE h AS SELECT id, md5(id::text) AS tok FROM generate_series(1, 500000) id;
CREATE INDEX h_btree ON h (tok);
CREATE INDEX h_hash  ON h USING hash (tok);
ANALYZE h;
SELECT relname, pg_size_pretty(pg_relation_size(oid))
FROM pg_class WHERE relname IN ('h_btree','h_hash') ORDER BY 1;     -- h_btree 28 MB, h_hash 16 MB

EXPLAIN (COSTS OFF) SELECT * FROM h WHERE tok = md5('777');         -- Index Scan using h_hash
DROP INDEX h_btree;
EXPLAIN (COSTS OFF) SELECT * FROM h WHERE tok > md5('777') ORDER BY tok LIMIT 3;
-- Limit -> Sort -> Seq Scan (hash индекс не помогает)
CREATE UNIQUE INDEX h_uq ON h USING hash (tok);
-- ERROR: access method "hash" does not support unique indexes
```
Проверь себя: B-tree 28 МБ, hash 16 МБ; равенство планировщик берёт из hash даже при наличии B-tree. Hash умеет только `=`: нет диапазонов, сортировки, `LIKE`, `UNIQUE` и индексного покрытия (`INCLUDE`). Он компактнее на длинных ключах и после PostgreSQL 10 надёжен (пишется в WAL), но выигрыш по скорости редко стоит потери гибкости; на практике почти всегда берут B-tree.
</details>

### 7. BRIN и корреляция
Сравни B-tree и BRIN индексы по `created_at` на двух копиях заказов: `tmp_sorted` (отсортирована по `created_at`) и `tmp_rand` (в порядке вставки). Размеры, планы запроса «неделя мая 2024», и почему BRIN работает только на одной из копий.

<details><summary>Решение</summary>

```sql
CREATE TABLE tmp_sorted AS SELECT * FROM orders ORDER BY created_at, id;
CREATE TABLE tmp_rand   AS SELECT * FROM orders;
ANALYZE tmp_sorted; ANALYZE tmp_rand;
SELECT tablename, round(correlation::numeric, 3) AS corr FROM pg_stats
WHERE tablename IN ('tmp_sorted','tmp_rand') AND attname = 'created_at';
-- tmp_sorted 1.000,  tmp_rand 0.005

CREATE INDEX s_btree ON tmp_sorted (created_at);
CREATE INDEX s_brin  ON tmp_sorted USING brin (created_at);
CREATE INDEX r_brin  ON tmp_rand   USING brin (created_at);
SELECT indexrelname, pg_size_pretty(pg_relation_size(indexrelid))
FROM pg_stat_user_indexes WHERE relname IN ('tmp_sorted','tmp_rand') ORDER BY 1;
-- r_brin 24 kB, s_brin 24 kB, s_btree 21 MB

EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF, SUMMARY OFF, BUFFERS OFF)
SELECT count(*) FROM tmp_rand WHERE created_at >= '2024-05-01' AND created_at < '2024-05-08';
-- Parallel Seq Scan: BRIN игнорируется

DROP INDEX s_btree; ANALYZE tmp_sorted;
EXPLAIN (ANALYZE, COSTS OFF, TIMING OFF, SUMMARY OFF, BUFFERS OFF)
SELECT count(*) FROM tmp_sorted WHERE created_at >= '2024-05-01' AND created_at < '2024-05-08';
-- Bitmap Heap Scan (actual rows=6398), Heap Blocks: lossy=256, Bitmap Index Scan on s_brin

DROP TABLE tmp_sorted, tmp_rand;
```
Проверь себя: корреляция 1.000 и 0.005; BRIN занимает 24 КБ против 21 МБ у B-tree; на отсортированной копии BRIN находит 6398 строк, читая 256 блоков из ~8700 (с повторной проверкой, `Rows Removed by Index Recheck`), на случайной планировщик выбирает `Seq Scan`. BRIN хранит минимум и максимум для каждой группы блоков (по умолчанию 128), поэтому полезен только когда значения лежат на диске в порядке, близком к сортировке: журналы, события, временные ряды (append-only). Таблицы удаляй явно (`DROP TABLE`): это обычные таблицы.
</details>

### 8. Первичный ключ: UUID против последовательности
Вставь в две временные таблицы по 300000 строк: ключ `bigint` по порядку и случайный `uuid` (`gen_random_uuid()`). Сравни размеры индексов первичного ключа и таблиц. Почему они различаются?

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE pk_seq  (id bigint PRIMARY KEY, pad text);
CREATE TEMP TABLE pk_uuid (id uuid   PRIMARY KEY, pad text);
INSERT INTO pk_seq  SELECT g, 'x' FROM generate_series(1, 300000) g;
INSERT INTO pk_uuid SELECT gen_random_uuid(), 'x' FROM generate_series(1, 300000);

SELECT pg_size_pretty(pg_relation_size('pk_seq_pkey')),  pg_size_pretty(pg_relation_size('pk_uuid_pkey'));
-- 6600 kB, 11 MB
SELECT pg_size_pretty(pg_relation_size('pk_seq')), pg_size_pretty(pg_relation_size('pk_uuid'));
-- 13 MB, 15 MB
```
Проверь себя: индекс 6600 КБ против 11 МБ (в 1.7 раза больше), таблица 13 против 15 МБ. `uuid` занимает 16 байт против 8 у `bigint`, но главное — случайный ключ вставляется в произвольные листья B-tree: страницы делятся пополам, остаются полупустыми, кеш заполняется ровно и запись в WAL растёт. Последовательный ключ всегда пишется в правый край индекса, страницы заполнены плотно. Если нужен UUID, выбирай версию, упорядоченную по времени (UUIDv7, в PostgreSQL 18 есть `uuidv7()`; в 17 функции нет, её пишут сами или берут расширение), а не v4.
</details>

### 9. Найти дубликаты и лишние индексы
На копии `oc` (заказы до 100000) созданы индексы: `oc_a (customer_id)`, `oc_b (customer_id)`, `oc_c (customer_id, created_at)`, `oc_d (customer_id, created_at)`, `oc_e (created_at, customer_id)`. Найди запросом к каталогу точные дубликаты и индексы, префикс которых уже покрыт другим.

<details><summary>Решение</summary>

```sql
CREATE TEMP TABLE oc AS SELECT * FROM orders WHERE id <= 100000;
CREATE INDEX oc_a ON oc (customer_id);
CREATE INDEX oc_b ON oc (customer_id);
CREATE INDEX oc_c ON oc (customer_id, created_at);
CREATE INDEX oc_d ON oc (customer_id, created_at);
CREATE INDEX oc_e ON oc (created_at, customer_id);

-- 1. точные дубликаты: одинаковые столбцы, классы операторов, условия
SELECT array_agg(i.indexrelid::regclass ORDER BY i.indexrelid::regclass::text) AS dup_group
FROM pg_index i
WHERE indrelid = 'oc'::regclass
GROUP BY indrelid, indkey, indclass, indoption, coalesce(indexprs::text, ''), coalesce(indpred::text, '')
HAVING count(*) > 1 ORDER BY 1;
-- {oc_a,oc_b}, {oc_c,oc_d}

-- 2. индекс, ключ которого является началом ключа другого
SELECT a.indexrelid::regclass AS redundant, b.indexrelid::regclass AS covered_by
FROM pg_index a
JOIN pg_index b ON b.indrelid = a.indrelid AND b.indexrelid <> a.indexrelid
 AND (b.indkey::text = a.indkey::text OR b.indkey::text LIKE a.indkey::text || ' %')
WHERE a.indrelid = 'oc'::regclass AND NOT a.indisunique
  AND a.indpred IS NULL AND a.indexprs IS NULL
ORDER BY 1, 2;
-- oc_a ← oc_b, oc_c, oc_d;  oc_b ← oc_a, oc_c, oc_d;  oc_c ↔ oc_d
```
Проверь себя: группы дубликатов `{oc_a,oc_b}` и `{oc_c,oc_d}`; индексы `oc_a` и `oc_b` полностью покрываются `oc_c`/`oc_d` (запрос по `customer_id` использует префикс составного индекса); `oc_e` с обратным порядком столбцов нужен для другого запроса и в список не попадает. Всего пять индексов занимают 12 МБ, из них нужны два (`oc_c` и `oc_e`). Перед удалением проверь `pg_stat_user_indexes.idx_scan` за долгий срок (счётчик сбрасывается) и нет ли индекса, обслуживающего уникальность или внешний ключ.
</details>
