# Транзакции и блокировки

Сначала решай сам, потом открывай спойлер. Решения запущены на PostgreSQL 17 на данных из [init.sql](../database/init.sql); числа в «Проверь себя» верны именно для них. Схема и запуск: [README](../README.md).

**Как выполнять.** В большинстве задач нужны два сеанса `psql` одновременно: открой два терминала с `docker exec -it learn-postgres psql -U admin -d shop` и выполняй шаги в указанном порядке (`A` и `B` — разные терминалы). Все сценарии проверены в двух параллельных сеансах; в проверке порядок шагов задавался паузами `pg_sleep`, вручную пауз не нужно. Уровень изоляции по умолчанию `read committed`, `deadlock_timeout = 1s`.

**Подготовка** (один раз, в любом сеансе). Задачи работают на трёх учебных таблицах `tmp_*`, `shop` не затрагивается:

```sql
CREATE TABLE tmp_acc (id int PRIMARY KEY, owner text, balance numeric NOT NULL);
INSERT INTO tmp_acc VALUES (1, 'ann', 1000), (2, 'bob', 1000);
CREATE TABLE tmp_jobs (id int PRIMARY KEY, status text NOT NULL DEFAULT 'pending', worker text);
INSERT INTO tmp_jobs(id) SELECT g FROM generate_series(1, 10) g;
CREATE TABLE tmp_oncall (doctor text PRIMARY KEY, on_call boolean NOT NULL);
INSERT INTO tmp_oncall VALUES ('ann', true), ('bob', true);
```

Перед каждой задачей возвращай нужную таблицу в исходное состояние (`TRUNCATE` и повторная вставка). В конце: `DROP TABLE tmp_acc, tmp_jobs, tmp_oncall;`.

### 1. Атомарность, ROLLBACK и SAVEPOINT
Переведи 100 со счёта 1 на счёт 2 в одной транзакции. На середине сделай «ошибку» (деление на ноль) и откатись только до точки сохранения, не потеряв первое списание. Что происходит с транзакцией после ошибки без `SAVEPOINT`? И что будет, если нарушить `CHECK (balance >= 0)` в конце?

<details><summary>Решение</summary>

```sql
BEGIN;
UPDATE tmp_acc SET balance = balance - 100 WHERE id = 1;     -- UPDATE 1
SAVEPOINT sp;
UPDATE tmp_acc SET balance = balance + 100 WHERE id = 99;    -- UPDATE 0 (такого счёта нет)
SELECT 1/0;                                                  -- ERROR: division by zero
SELECT 1;     -- ERROR: current transaction is aborted, commands ignored until end of transaction block
ROLLBACK TO sp;                                              -- транзакция снова рабочая
UPDATE tmp_acc SET balance = balance + 100 WHERE id = 2;     -- UPDATE 1
COMMIT;
SELECT * FROM tmp_acc ORDER BY id;                           -- 1 ann 900, 2 bob 1100

ALTER TABLE tmp_acc ADD CHECK (balance >= 0);
BEGIN;
UPDATE tmp_acc SET balance = balance - 500 WHERE id = 1;     -- UPDATE 1
UPDATE tmp_acc SET balance = balance + 500 WHERE id = 2;     -- UPDATE 1
UPDATE tmp_acc SET balance = balance - 5000 WHERE id = 1;    -- ERROR: violates check constraint "tmp_acc_balance_check"
COMMIT;                                                      -- выдаст ROLLBACK
SELECT * FROM tmp_acc ORDER BY id;                           -- по-прежнему 900 и 1100
```
Проверь себя: после `ROLLBACK TO sp` и `COMMIT` балансы 900 и 1100: первое списание сохранилось, а неудачный участок откатился; после ошибки без `SAVEPOINT` любая команда отвечает `current transaction is aborted` до `ROLLBACK`; во втором блоке ошибка проверки отменила **всю** транзакцию, включая два удачных `UPDATE`, поэтому `COMMIT` на деле сработал как `ROLLBACK`. `SAVEPOINT` создаёт вложенную точку отката: ORM использует его для «вложенных» транзакций и для `try/catch` вокруг одного оператора.
</details>

### 2. READ COMMITTED против REPEATABLE READ
Сеанс A читает баланс счёта 1 два раза с паузой, а B между чтениями списывает с него 100 и фиксирует. Что увидит A при `READ COMMITTED` и что при `REPEATABLE READ`?

<details><summary>Решение</summary>

```sql
-- A: BEGIN;                                      (затем второй прогон: BEGIN ISOLATION LEVEL REPEATABLE READ;)
-- A: SELECT balance FROM tmp_acc WHERE id = 1;   -- 1000
-- B: UPDATE tmp_acc SET balance = balance - 100 WHERE id = 1;   -- автокоммит
-- A: SELECT balance FROM tmp_acc WHERE id = 1;   -- READ COMMITTED: 900;  REPEATABLE READ: 1000
-- A: COMMIT;
```
Проверь себя: при `READ COMMITTED` A видит 1000, затем 900 (неповторяющееся чтение: каждый оператор получает свежий снимок), при `REPEATABLE READ` оба раза 1000 (снимок один на транзакцию). В PostgreSQL `REPEATABLE READ` уже исключает и фантомные строки (строже стандарта SQL), грязное чтение невозможно вообще: уровень `READ UNCOMMITTED` ведёт себя как `READ COMMITTED`. Снимок строится при первом операторе транзакции, а не при `BEGIN`.
</details>

### 3. Конфликт обновления на REPEATABLE READ
A открывает транзакцию `REPEATABLE READ` и читает баланс, B успевает изменить ту же строку и зафиксировать, затем A пытается обновить эту же строку. Что произойдёт и что делать приложению?

<details><summary>Решение</summary>

```sql
-- A: BEGIN ISOLATION LEVEL REPEATABLE READ;
-- A: SELECT balance FROM tmp_acc WHERE id = 1;                    -- 1000
-- B: UPDATE tmp_acc SET balance = balance - 100 WHERE id = 1;     -- автокоммит, баланс 900
-- A: UPDATE tmp_acc SET balance = balance + 50 WHERE id = 1;
--    ERROR: could not serialize access due to concurrent update
-- A: ROLLBACK;
SELECT balance FROM tmp_acc WHERE id = 1;                          -- 900
```
Проверь себя: A получает `ERROR: could not serialize access due to concurrent update` (код `40001`), итоговый баланс 900 (изменение B уцелело, обновление A не применилось). При `REPEATABLE READ` строка, изменённая после снимка, не может быть обновлена: вместо «перезаписать молча» PostgreSQL отказывает. При `READ COMMITTED` тот же `UPDATE` просто перечитал бы новую версию и применился бы. Приложение, работающее на `REPEATABLE READ` и `SERIALIZABLE`, обязано повторять транзакцию целиком при ошибках `40001` и `40P01`.
</details>

### 4. Потерянное обновление
Классическая ошибка: приложение читает баланс, считает новое значение в коде и пишет его обратно. A добавляет 100, B списывает 100, оба начинают с 1000. Что получится? Покажи три способа сделать корректно.

<details><summary>Решение</summary>

```sql
-- Ошибочный вариант: «прочитал, посчитал в клиенте, записал» (psql: \gset хранит значение в переменной)
-- A: BEGIN;  SELECT balance AS b FROM tmp_acc WHERE id = 1 \gset                -- b = 1000
-- B: BEGIN;  SELECT balance AS b FROM tmp_acc WHERE id = 1 \gset                -- b = 1000
-- B: UPDATE tmp_acc SET balance = :b - 100 WHERE id = 1;  COMMIT;               -- 900
-- A: UPDATE tmp_acc SET balance = :b + 100 WHERE id = 1;  COMMIT;               -- 1100 (списание B потеряно)

-- Способ 1: арифметика в самом UPDATE (атомарно)
UPDATE tmp_acc SET balance = balance + 100 WHERE id = 1;     -- и такое же -100 в другом сеансе: итог 1000

-- Способ 2: пессимистичная блокировка при чтении
-- A: BEGIN;  SELECT balance AS b FROM tmp_acc WHERE id = 1 FOR UPDATE \gset
-- B: BEGIN;  SELECT balance AS b FROM tmp_acc WHERE id = 1 FOR UPDATE \gset     -- ждёт, пока A не завершится
-- A: UPDATE tmp_acc SET balance = :b + 100 WHERE id = 1;  COMMIT;
-- B: (разблокирован, b = 1100)  UPDATE tmp_acc SET balance = :b - 100 WHERE id = 1;  COMMIT;   -- итог 1000

-- Способ 3: оптимистичная проверка версии
UPDATE tmp_acc SET balance = :b + 100 WHERE id = 1 AND balance = :b;   -- UPDATE 0 => кто-то успел, повторить
```
Проверь себя: ошибочный вариант даёт итог 1100 вместо 1000, и никакая ошибка не сообщается; способ 1 и способ 2 дают 1000. Способ 1 самый дешёвый и годится, когда новое значение выражается через старое; способ 2 нужен, когда решение принимается в коде по прочитанному значению; способ 3 хранит версию (`version`/`updated_at`) и не блокирует, но требует повторов. Выбирай по тому, как часто на одну строку приходятся конкурентные записи.
</details>

### 5. Очередь задач: FOR UPDATE SKIP LOCKED
В `tmp_jobs` десять задач. Два воркера A и B одновременно берут по три `pending` задачи в работу. Как сделать, чтобы они не ждали друг друга и не брали одно и то же?

<details><summary>Решение</summary>

```sql
-- A: BEGIN;
-- A: UPDATE tmp_jobs SET status = 'running', worker = 'A'
--    WHERE id IN (SELECT id FROM tmp_jobs WHERE status = 'pending' ORDER BY id LIMIT 3
--                 FOR UPDATE SKIP LOCKED)
--    RETURNING id;                                -- 1, 2, 3
-- B: BEGIN;
-- B: UPDATE tmp_jobs SET status = 'running', worker = 'B'
--    WHERE id IN (SELECT id FROM tmp_jobs WHERE status = 'pending' ORDER BY id LIMIT 3
--                 FOR UPDATE SKIP LOCKED)
--    RETURNING id;                                -- 4, 5, 6 (порядок строк в RETURNING не гарантирован)
-- A: COMMIT;   B: COMMIT;
SELECT status, worker, count(*) FROM tmp_jobs GROUP BY 1, 2 ORDER BY 1, 2;
-- pending 4, running A 3, running B 3
```
Проверь себя: A получает 1, 2, 3, B не ждёт и получает 4, 5, 6; в итоге `pending` — 4, `running` — по 3 на воркера. `SKIP LOCKED` пропускает строки, заблокированные чужими транзакциями, а не ждёт их: на этом строят очереди задач прямо в PostgreSQL, где любое число воркеров безопасно берёт непересекающиеся пачки. Платой становится нестрогий порядок (пропущенная строка может обработаться позже последующих) и необходимость завершать транзакции быстро или хранить статус `running` с таймаутом, чтобы упавший воркер не «потерял» задачу.
</details>

### 6. NOWAIT и lock_timeout
То же, но B не должен ждать вовсе, а в другом варианте ждёт не дольше полсекунды. Что вернёт каждый вариант?

<details><summary>Решение</summary>

```sql
-- A: BEGIN;  UPDATE tmp_jobs SET status = 'running', worker = 'A' WHERE id <= 3;   -- держит блокировки строк 1–3

-- B (вариант 1, NOWAIT):
BEGIN;
SELECT id FROM tmp_jobs WHERE id <= 3 FOR UPDATE NOWAIT;
-- ERROR: could not obtain lock on row in relation "tmp_jobs"
ROLLBACK;

-- B (вариант 2, lock_timeout):
BEGIN;
SET LOCAL lock_timeout = '500ms';
UPDATE tmp_jobs SET worker = 'B' WHERE id <= 3;
-- ERROR: canceling statement due to lock timeout
-- CONTEXT: while updating tuple (0,1) in relation "tmp_jobs"
ROLLBACK;

-- A: COMMIT;
```
Проверь себя: `NOWAIT` отказывает мгновенно с `could not obtain lock on row`, `lock_timeout` — через указанное время с `canceling statement due to lock timeout`; после `COMMIT` A в таблице `running`/`A` — 3 строки. Без этих настроек B просто ждёт, пока A не зафиксирует или не откатит транзакцию: в продакшене это превращается в цепочку ожидающих запросов. Для миграций схемы (`ALTER TABLE` берёт тяжёлые блокировки) принято ставить `lock_timeout` и повторять.
</details>

### 7. Взаимная блокировка
Два сеанса переводят деньги между одними и теми же счетами в противоположном порядке: A сначала меняет счёт 1, потом 2; B сначала 2, потом 1, с паузой между шагами. Что происходит и как избежать?

<details><summary>Решение</summary>

```sql
-- A: BEGIN;  UPDATE tmp_acc SET balance = balance - 10 WHERE id = 1;
-- B: BEGIN;  UPDATE tmp_acc SET balance = balance - 10 WHERE id = 2;
-- A: UPDATE tmp_acc SET balance = balance + 10 WHERE id = 2;   -- ждёт B
-- B: UPDATE tmp_acc SET balance = balance + 10 WHERE id = 1;   -- ждёт A, через deadlock_timeout (1 с) одна из транзакций:
--    ERROR: deadlock detected
--    DETAIL: Process 1015 waits for ShareLock on transaction 1527; blocked by process 1016.
--            Process 1016 waits for ShareLock on transaction 1526; blocked by process 1015.
-- уцелевшая транзакция завершается COMMIT, жертва откатывается

-- Исправление: брать блокировки в одном порядке (по возрастанию id)
-- B: BEGIN;  UPDATE tmp_acc SET balance = balance + 10 WHERE id = 1;  UPDATE tmp_acc SET balance = balance - 10 WHERE id = 2;  COMMIT;
```
Проверь себя: одна из двух транзакций получает `deadlock detected` (какая именно — не определено; в проверке это был A), вторая завершается; уцелела транзакция B: счета стали 1010 и 990. После исправления порядка deadlock исчезает, и результат двух переводов в сумме нулевой: 1000 и 1000. PostgreSQL обнаруживает цикл ожидания через `deadlock_timeout` и убивает одну из участниц. Лечение — единый порядок захвата ресурсов (сортировка id перед обновлением), короткие транзакции и повтор при `40P01`.
</details>

### 8. Write skew и SERIALIZABLE
Правило: в смене должен оставаться хотя бы один дежурный врач. Оба врача (`tmp_oncall`) на дежурстве. A и B одновременно проверяют, что дежурных двое, и снимают с дежурства каждый себя. Что получится на `REPEATABLE READ` и что на `SERIALIZABLE`?

<details><summary>Решение</summary>

```sql
-- A: BEGIN ISOLATION LEVEL REPEATABLE READ;           (второй прогон: SERIALIZABLE у обоих)
-- A: SELECT count(*) FROM tmp_oncall WHERE on_call;   -- 2
-- B: BEGIN ISOLATION LEVEL REPEATABLE READ;
-- B: SELECT count(*) FROM tmp_oncall WHERE on_call;   -- 2
-- B: UPDATE tmp_oncall SET on_call = false WHERE doctor = 'bob';
-- A: UPDATE tmp_oncall SET on_call = false WHERE doctor = 'ann';
-- B: COMMIT;
-- A: COMMIT;
SELECT * FROM tmp_oncall ORDER BY 1;
```
Проверь себя: при `REPEATABLE READ` оба `COMMIT` проходят и дежурных не остаётся (`ann` — `f`, `bob` — `f`): это **write skew** (две транзакции читают общее условие, пишут в разные строки, и каждая по отдельности согласована со снимком). При `SERIALIZABLE` вторая зафиксированная получает `ERROR: could not serialize access due to read/write dependencies among transactions` с `HINT: The transaction might succeed if retried`, в таблице остаётся один дежурный (`ann` — `t`, `bob` — `f`; кто проиграет, не определено). Строгая изоляция не блокирует (она отслеживает зависимости), поэтому приложение **обязано** повторять транзакцию при `40001`. Альтернатива без `SERIALIZABLE`: `SELECT ... FOR UPDATE` по всем дежурным или ограничение-триггер.
</details>

### 9. Рекомендательные (advisory) блокировки
Нужно, чтобы одну и ту же задачу (например, пересчёт отчёта `42`) одновременно запускал только один процесс, причём ни одна строка таблицы для этого не нужна. Как? Что вернёт попытка захвата у второго сеанса?

<details><summary>Решение</summary>

```sql
-- A: SELECT pg_advisory_lock(42);                        -- захвачено, ждать не пришлось
-- B: SELECT pg_try_advisory_lock(42);                    -- f   (занято)
-- A: SELECT pg_advisory_unlock(42);                      -- t
-- B: SELECT pg_try_advisory_lock(42);                    -- t   (теперь свободно)
-- B: SELECT pg_advisory_unlock(42);

-- вариант с автоснятием в конце транзакции
BEGIN;
SELECT pg_advisory_xact_lock(42);
-- ... работа ...
COMMIT;                                                   -- блокировка снята сама
```
Проверь себя: второй сеанс при занятой блокировке получает `f`, после освобождения `t`. Рекомендательная блокировка — просто число (или пара чисел), которое приложение захватывает по договорённости: СУБД ничего не защищает сама. `pg_advisory_lock` ждёт, `pg_try_...` возвращает сразу; сеансовая блокировка живёт до `unlock` или закрытия соединения (с пулом соединений это ловушка: освободи явно), `..._xact_...` снимается по завершении транзакции. Применение: единственный планировщик (leader election), миграции, сериализация по ключу без строки в таблице.
</details>

### 10. Кто кого блокирует
Сеанс A держит транзакцию с `UPDATE` счёта 1 (и спит), сеанс B пытается обновить ту же строку и висит. Из третьего сеанса C найди, кто ждёт, кого и на каком ресурсе.

<details><summary>Решение</summary>

```sql
-- A: BEGIN;  UPDATE tmp_acc SET balance = balance + 1 WHERE id = 1;      (транзакцию пока не завершай)
-- B: UPDATE tmp_acc SET balance = balance + 1 WHERE id = 1;              (зависает)

-- C:
SELECT pid, pg_blocking_pids(pid) AS blocked_by, wait_event_type, wait_event, state, left(query, 50) AS query
FROM pg_stat_activity
WHERE datname = current_database() AND cardinality(pg_blocking_pids(pid)) > 0;
--  1143 | {1136} | Lock | transactionid | active | UPDATE tmp_acc SET balance = balance + 1 WHERE id

SELECT a.pid AS blocker, left(a.query, 40) AS blocker_query, a.state
FROM pg_stat_activity a
WHERE a.pid IN (SELECT unnest(pg_blocking_pids(b.pid)) FROM pg_stat_activity b WHERE b.datname = current_database());

-- A: COMMIT;     -- B продолжит; при зависшем блокирующем сеансе: SELECT pg_cancel_backend(pid) или pg_terminate_backend(pid)
```
Проверь себя: ожидающий процесс (в проверке pid 1143) имеет `blocked_by = {1136}`, `wait_event_type = Lock`, `wait_event = transactionid`; блокирующий — тот, у кого открыта транзакция (в «боевом» случае у него будет `state = idle in transaction`: приложение забыло завершить транзакцию). `pg_blocking_pids(pid)` возвращает массив pid, на которых ждёт сеанс, это основной инструмент разбора зависаний; `pg_locks` показывает сами блокировки (`granted = false` у ожидающих). Сначала `pg_cancel_backend` (отмена запроса), потом, если не помогло, `pg_terminate_backend` (разрыв сеанса). Защита от «забытых» транзакций: `idle_in_transaction_session_timeout`.
</details>
