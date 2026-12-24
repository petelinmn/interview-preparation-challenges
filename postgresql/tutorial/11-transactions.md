# Урок 11. Транзакции и блокировки

Время: ~45 минут. Схема и запуск: [README](../README.md). Подробно (с двумя сеансами): [15-transactions-locks.md](../exercises/15-transactions-locks.md).

## C# → SQL

| .NET | PostgreSQL |
|---|---|
| `using var tx = db.Database.BeginTransaction()` | `BEGIN;` |
| `tx.Commit()` | `COMMIT;` |
| `tx.Rollback()`, исключение внутри `using` | `ROLLBACK;` |
| `SaveChanges()` (неявная транзакция) | одиночная команда — сама по себе транзакция (autocommit) |
| вложенная «частичная» отмена | `SAVEPOINT s; ... ROLLBACK TO s;` |
| `IsolationLevel.ReadCommitted`/`Serializable` | `BEGIN ISOLATION LEVEL ...` |
| `[Timestamp] byte[] RowVersion` (оптимистичная блокировка) | колонка `version` + `UPDATE ... WHERE id = ? AND version = ?` |
| `lock`, `SemaphoreSlim` | `SELECT ... FOR UPDATE`, advisory-блокировки |
| `Task`-очередь с конкурентными потребителями | `FOR UPDATE SKIP LOCKED` |

## Главное

**ACID.** Транзакция — атомарная (всё или ничего), согласованная (ограничения соблюдены), изолированная (параллельные транзакции не мешают), долговечная (после `COMMIT` данные не пропадут). **В PostgreSQL откатывается и DDL** (`CREATE`, `ALTER`, `DROP`).

**Ошибка внутри транзакции ломает её:** все последующие команды отвергаются (`current transaction is aborted`) до `ROLLBACK`. `SAVEPOINT` позволяет откатить только неудачную часть.

**Уровни изоляции** (по умолчанию `READ COMMITTED`):
* `READ COMMITTED` — каждый запрос видит данные, зафиксированные к его началу; два одинаковых `SELECT` в одной транзакции могут увидеть разное;
* `REPEATABLE READ` — вся транзакция видит один «снимок» на момент первого запроса; конфликтующее `UPDATE` падает с `could not serialize access`;
* `SERIALIZABLE` — как будто транзакции шли строго по очереди; нужно **повторять** транзакцию при `serialization_failure` (SQLSTATE 40001);
* `READ UNCOMMITTED` в PostgreSQL ведёт себя как `READ COMMITTED` (грязного чтения нет).

**Читатели не блокируют писателей и наоборот (MVCC).** Блокируются конкурирующие записи в одну строку: второй `UPDATE` ждёт `COMMIT`/`ROLLBACK` первого. Долгая открытая транзакция опасна: держит блокировки и мешает очистке (`VACUUM`).

**«Прочитал, проверил, записал» без блокировки — гонка.** Решения: атомарный `UPDATE ... SET qty = qty - 1 WHERE qty > 0` (проверка в самом `WHERE`), `SELECT ... FOR UPDATE` (заблокировать строки до конца транзакции), оптимистичная версия, `SERIALIZABLE` с повтором. **`FOR UPDATE SKIP LOCKED`** — «взять незанятую задачу» (очередь на таблице); `NOWAIT` — упасть, если строка занята.

**Взаимные блокировки (deadlock)** возникают, когда две транзакции берут одни и те же блокировки в разном порядке. PostgreSQL обнаруживает цикл и отменяет одну из транзакций. Профилактика: единый порядок захвата (например, по возрастанию `id`) и короткие транзакции.

**Правила работы из кода:** транзакция должна быть короткой, внутри неё нельзя ждать пользователя или внешний сервис; при ошибке — `ROLLBACK`; операции с внешним миром (письмо, платёж) — вне транзакции или по схеме «outbox»; идемпотентность через `ON CONFLICT`.

## Примеры

Атомарный перевод между счетами: нарушение `CHECK` отменяет **всю** транзакцию.

```sql
BEGIN;
CREATE TEMP TABLE t_acc (id int PRIMARY KEY, balance numeric NOT NULL CHECK (balance >= 0));
INSERT INTO t_acc VALUES (1, 100), (2, 50);
UPDATE t_acc SET balance = balance + 150 WHERE id = 2;
UPDATE t_acc SET balance = balance - 150 WHERE id = 1;
SELECT * FROM t_acc ORDER BY id;
ROLLBACK;
SELECT 'после ROLLBACK ничего не осталось' AS note;
```

Результат:

```text
INSERT 0 2
UPDATE 1
ERROR:  new row for relation "t_acc" violates check constraint "t_acc_balance_check"
DETAIL:  Failing row contains (1, -50).
ERROR:  current transaction is aborted, commands ignored until end of transaction block
               note
-----------------------------------
 после ROLLBACK ничего не осталось
(1 row)
```

`SAVEPOINT` — частичный откат:

```sql
BEGIN;
CREATE TEMP TABLE t_log (msg text);
INSERT INTO t_log VALUES ('step 1');
SAVEPOINT s1;
INSERT INTO t_log VALUES ('step 2 (будет отменён)');
ROLLBACK TO s1;
INSERT INTO t_log VALUES ('step 3');
SELECT * FROM t_log ORDER BY msg;
ROLLBACK;
```

Результат:

```text
INSERT 0 1
INSERT 0 1
INSERT 0 1
  msg
--------
 step 1
 step 3
(2 rows)
```

Уровень изоляции и `FOR UPDATE SKIP LOCKED` в одном сеансе:

```sql
BEGIN ISOLATION LEVEL REPEATABLE READ;
SHOW transaction_isolation;
SELECT id FROM orders WHERE status = 'new' ORDER BY id LIMIT 3 FOR UPDATE SKIP LOCKED;
ROLLBACK;
```

Результат:

```text
 transaction_isolation
-----------------------
 repeatable read
(1 row)

 id
----
  5
 17
 33
(3 rows)
```

Атомарное списание остатка с проверкой в `WHERE` (без гонки «прочитал-записал»):

```sql
BEGIN;
CREATE TEMP TABLE t_stock (sku text PRIMARY KEY, qty int NOT NULL);
INSERT INTO t_stock VALUES ('A', 1);
UPDATE t_stock SET qty = qty - 1 WHERE sku = 'A' AND qty > 0 RETURNING qty;
UPDATE t_stock SET qty = qty - 1 WHERE sku = 'A' AND qty > 0 RETURNING qty;
ROLLBACK;
```

Результат:

```text
INSERT 0 1
 qty
-----
   0
(1 row)

UPDATE 1
 qty
-----
(0 rows)

UPDATE 0
```

Два сеанса (запусти в двух окнах `psql`; вывод зависит от порядка и здесь не автоматизирован):

| Шаг | Сеанс 1 | Сеанс 2 |
|---|---|---|
| 1 | `BEGIN; UPDATE orders SET status='paid' WHERE id = 1;` | |
| 2 | | `UPDATE orders SET status='cancelled' WHERE id = 1;` — **ждёт** |
| 3 | `COMMIT;` | выполняется после `COMMIT` первого |
| 4 | | `SELECT status FROM orders WHERE id = 1;` → `cancelled` (последняя запись побеждает) |

## Упражнения

### 1. Перевод денег
В временной таблице счетов реализуй перевод 30 со счёта 1 на счёт 2 в одной транзакции и проверь сумму до и после (`sum(balance)` не меняется).

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_acc (id int PRIMARY KEY, balance numeric NOT NULL CHECK (balance >= 0));
INSERT INTO t_acc VALUES (1, 100), (2, 50);
SELECT sum(balance) AS before FROM t_acc;
UPDATE t_acc SET balance = balance - 30 WHERE id = 1;
UPDATE t_acc SET balance = balance + 30 WHERE id = 2;
SELECT sum(balance) AS after FROM t_acc;
SELECT * FROM t_acc ORDER BY id;
ROLLBACK;
```

Результат:

```text
INSERT 0 2
 before
--------
    150
(1 row)

UPDATE 1
UPDATE 1
 after
-------
   150
(1 row)

 id | balance
----+---------
  1 |      70
  2 |      80
(2 rows)
```

Обе операции либо применяются вместе, либо ни одна. В приложении оберни их в транзакцию и при исключении вызови `ROLLBACK`.
</details>

### 2. Сломанная транзакция
Выполни в транзакции команду с ошибкой, а затем корректную. Что произойдёт? Как продолжить транзакцию после ошибки?

<details><summary>Решение</summary>

```sql
BEGIN;
SELECT 1 / 0;
SELECT 'ещё работаю?' AS q;
ROLLBACK;
```

Результат:

```text
ERROR:  division by zero
ERROR:  current transaction is aborted, commands ignored until end of transaction block
```

После ошибки транзакция в состоянии «aborted», следующие команды отвергаются. Чтобы продолжить, нужен `SAVEPOINT` перед рискованной командой и `ROLLBACK TO` после ошибки:

```sql
BEGIN;
SAVEPOINT risky;
SELECT 1 / 0;
ROLLBACK TO risky;
SELECT 'продолжаю' AS q;
ROLLBACK;
```

Результат:

```text
ERROR:  division by zero
     q
-----------
 продолжаю
(1 row)
```
</details>

### 3. Идемпотентная вставка
Платёж с ключом идемпотентности не должен записываться дважды при повторной отправке. Реализуй таблицу и вставку, безопасную для повторов.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_pay (key text PRIMARY KEY, amount numeric NOT NULL);
INSERT INTO t_pay VALUES ('req-1', 10) ON CONFLICT (key) DO NOTHING RETURNING key;
INSERT INTO t_pay VALUES ('req-1', 10) ON CONFLICT (key) DO NOTHING RETURNING key;
SELECT count(*) AS rows FROM t_pay;
ROLLBACK;
```

Результат:

```text
  key
-------
 req-1
(1 row)

INSERT 0 1
 key
-----
(0 rows)

INSERT 0 0
 rows
------
    1
(1 row)
```

Второй `INSERT` ничего не вставил и ничего не вернул: клиент по пустому `RETURNING` понимает, что запрос повторный. Уникальный ключ защищает и при гонке двух одновременных запросов.
</details>

### 4. Очередь задач
Возьми две «задачи» (заказы со статусом `new`) и пометь их взятыми одним атомарным запросом, чтобы параллельные обработчики не пересекались.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_jobs AS SELECT id, status FROM orders WHERE status = 'new' AND id <= 60;
UPDATE t_jobs SET status = 'taken'
WHERE id IN (SELECT id FROM t_jobs WHERE status = 'new' ORDER BY id LIMIT 2 FOR UPDATE SKIP LOCKED)
RETURNING id, status;
ROLLBACK;
```

Результат:

```text
SELECT 5
 id | status
----+--------
  5 | taken
 17 | taken
(2 rows)

UPDATE 2
```

`FOR UPDATE SKIP LOCKED` в подзапросе пропускает строки, которые уже заблокировал другой обработчик, поэтому два воркера получат разные задачи и не будут ждать друг друга.
</details>

### 5. Оптимистичная блокировка
Реализуй «версию строки»: обновление проходит, только если версия не изменилась с момента чтения. Покажи успешное и конфликтное обновление.

<details><summary>Решение</summary>

```sql
BEGIN;
CREATE TEMP TABLE t_doc (id int PRIMARY KEY, body text, version int NOT NULL DEFAULT 1);
INSERT INTO t_doc VALUES (1, 'v1', 1);
-- клиент A читает версию 1 и сохраняет
UPDATE t_doc SET body = 'by A', version = version + 1 WHERE id = 1 AND version = 1 RETURNING version;
-- клиент B тоже читал версию 1: его обновление не затронет ни одной строки
UPDATE t_doc SET body = 'by B', version = version + 1 WHERE id = 1 AND version = 1 RETURNING version;
SELECT * FROM t_doc;
ROLLBACK;
```

Результат:

```text
INSERT 0 1
 version
---------
       2
(1 row)

UPDATE 1
 version
---------
(0 rows)

UPDATE 0
 id | body | version
----+------+---------
  1 | by A |       2
(1 row)
```

`UPDATE 0` означает конфликт: приложение перечитывает строку и предлагает пользователю повторить. Так работает `[Timestamp]`/`RowVersion` в EF Core.
</details>
