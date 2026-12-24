# Учебник SQL (PostgreSQL) для .NET-разработчика

13 коротких уроков: прочитал → выполнил примеры → решил мини-задания. Цель: за 2–3 дня начать уверенно писать SQL опытному программисту. Ты уже знаешь LINQ и Entity Framework; здесь разбирается то, **что происходит под ними** и как это записывается на SQL: соединения, агрегаты, оконные функции, индексы, транзакции. Диалект — PostgreSQL 17, база — интернет-магазин `shop` ([схема и запуск](../README.md)).

Главное отличие от C#: SQL **декларативен**. Ты описываешь результат (какие строки и колонки), а способ его получения выбирает планировщик. Поэтому нужно думать множествами («все строки сразу»), а не циклами, и проверять результат по плану выполнения.

## Подготовка

Нужен Docker. Команды из папки `postgresql/` (подробности в [README](../README.md)):

```bash
docker compose -f database/docker-compose.yml up -d
docker exec learn-postgres psql -U admin -d postgres -c "CREATE DATABASE shop"
docker exec -i learn-postgres psql -U admin -d shop -q < database/init.sql   # ~3-5 мин, один раз

docker exec -it learn-postgres psql -U admin -d shop                       # рабочий сеанс
```

Полезные команды `psql`: `\dt` (таблицы), `\d orders` (структура), `\di` (индексы), `\x` (вертикальный вывод), `\timing` (время запросов), `\q` (выход). Альтернатива консоли: DBeaver, Azure Data Studio или расширение PostgreSQL для VS Code.

## Как проходить урок

Каждый урок — один файл `NN-тема.md`:

| Часть | Зачем |
|---|---|
| таблица «C# → SQL» | сопоставление LINQ/EF и SQL |
| «Главное» | теория и ловушки |
| «Примеры» | запросы с настоящим результатом: выполни их сам и меняй |
| «Упражнения» | условие, решение под спойлером `<details>`, результат на данных `shop` |

1. Прочитай теорию и выполни примеры в `psql`.
2. Реши упражнение **сам**, и только потом открывай решение. Сравни результат со своим: числа и строки в решениях сняты на данных из [init.sql](../database/init.sql), поэтому у тебя должны получиться те же.
3. Блоки с пометкой «ERROR» в примерах показывают ожидаемые ошибки (нарушение ограничения, неверный запрос): они учат читать сообщения базы.

Запросы, меняющие данные или схему, в уроках выполняются **внутри `BEGIN ... ROLLBACK`** или над временными таблицами: база остаётся прежней. Делай так же, пока не привык. PostgreSQL умеет откатывать даже `CREATE TABLE` и `ALTER TABLE`.

## План на три дня

| Блок | Уроки | Примерно |
|---|---|---|
| **День 1. Выборка данных** | | |
| утро | [1 SELECT](01-select.md), [2 NULL и типы](02-nulls-types.md), [3 агрегаты](03-aggregates.md) | 2,5 ч |
| день | [4 JOIN](04-joins.md), [5 подзапросы и множества](05-subqueries.md) | 2 ч |
| **День 2. Продвинутые запросы и изменение данных** | | |
| утро | [6 CTE и окна](06-cte-windows.md), [7 даты, строки, jsonb](07-dates-text-json.md) | 2 ч |
| день | [8 INSERT/UPDATE/DELETE](08-dml.md), [9 таблицы и ограничения](09-ddl.md) | 2 ч |
| **День 3. Производительность и надёжность** | | |
| утро | [10 индексы и EXPLAIN](10-indexes-explain.md), [11 транзакции](11-transactions.md) | 2 ч |
| день | [12 представления, функции, триггеры](12-views-functions.md), [13 итоговые задачи](13-capstone.md) | 2 ч |

Если времени мало, обязательный минимум: 1–6, 8, 10, 11. Остальное догонишь по ходу работы.

## Уроки

| # | Урок | Темы | Упражнений |
|---|---|---|---|
| 1 | [SELECT](01-select.md) | `WHERE`, `ORDER BY`, `LIMIT`, `LIKE`, порядок выполнения, keyset-пагинация | 5 |
| 2 | [NULL, типы, CASE](02-nulls-types.md) | трёхзначная логика, `COALESCE`, `NULLIF`, `numeric` против `float` | 5 |
| 3 | [Агрегаты](03-aggregates.md) | `GROUP BY`, `HAVING`, `FILTER`, `string_agg`, `ROLLUP` | 6 |
| 4 | [JOIN](04-joins.md) | `INNER`/`LEFT`, антиджойн, `ON` против `WHERE`, размножение строк | 6 |
| 5 | [Подзапросы и множества](05-subqueries.md) | `EXISTS`, `NOT IN` и `NULL`, `LATERAL`, `UNION`, `DISTINCT ON` | 6 |
| 6 | [CTE и окна](06-cte-windows.md) | `WITH`, `row_number`, `lag`, рамки, `WITH RECURSIVE` | 6 |
| 7 | [Даты, строки, jsonb](07-dates-text-json.md) | `date_trunc`, `interval`, `generate_series`, регулярки, `->>`, `@>` | 6 |
| 8 | [DML](08-dml.md) | `RETURNING`, `UPDATE FROM`, `ON CONFLICT`, очередь на `DELETE` | 5 |
| 9 | [Таблицы и ограничения](09-ddl.md) | `PRIMARY KEY`, `FOREIGN KEY`, `CHECK`, `IDENTITY`, `ALTER TABLE` | 5 |
| 10 | [Индексы и EXPLAIN](10-indexes-explain.md) | B-tree, составные, частичные, покрывающие, чтение плана | 6 |
| 11 | [Транзакции](11-transactions.md) | `SAVEPOINT`, изоляция, `FOR UPDATE SKIP LOCKED`, оптимистичная блокировка | 5 |
| 12 | [Представления, функции, триггеры](12-views-functions.md) | `VIEW`, материализованные, `plpgsql`, триггеры, `CALL` | 5 |
| 13 | [Итоговые задачи](13-capstone.md) | отчёты по магазину: воронка, топ-N, сегменты, перцентили, рефералы | 6 |

## Шпаргалка C# → SQL

| C# / LINQ / EF Core | SQL (PostgreSQL) |
|---|---|
| `.Where(x => ...)` | `WHERE ...` |
| `.Select(x => new { ... })` | `SELECT a, b AS c` |
| `.OrderBy(a).ThenByDescending(b)` | `ORDER BY a, b DESC` |
| `.Skip(n).Take(m)` | `LIMIT m OFFSET n` |
| `.Count()`, `.Sum()`, `.Average()` | `count(*)`, `sum(x)`, `avg(x)` |
| `.GroupBy(...)` + `.Where` по группе | `GROUP BY` + `HAVING` |
| `.Join(...)`, `.Include(...)` | `JOIN ... ON ...` |
| `join ... into g from x in g.DefaultIfEmpty()` | `LEFT JOIN` |
| `.Any(...)`, `!.Any(...)` | `EXISTS (...)`, `NOT EXISTS (...)` |
| `ids.Contains(x.Id)` | `x.id IN (...)` |
| `.Distinct()` | `SELECT DISTINCT` |
| `.Union()`, `.Concat()`, `.Except()` | `UNION`, `UNION ALL`, `EXCEPT` |
| `x ?? y` | `COALESCE(x, y)` |
| `cond ? a : b` | `CASE WHEN cond THEN a ELSE b END` |
| `== null` | `IS NULL` |
| `DateTime.UtcNow` | `now()` |
| `Add` + `SaveChanges` | `INSERT ... RETURNING id` |
| `ExecuteUpdate` | `UPDATE ... SET ... WHERE ...` |
| `BeginTransaction()`, `Commit()` | `BEGIN`, `COMMIT` |
| `[Index]`, `[Key]`, `[Required]` | `CREATE INDEX`, `PRIMARY KEY`, `NOT NULL` |
| `Stopwatch` для запроса | `EXPLAIN (ANALYZE, BUFFERS)` |

## Десять ловушек (каждая разобрана в уроках)

1. **`= NULL` ничего не находит**: сравнивай через `IS NULL` / `IS DISTINCT FROM` (урок 2).
2. **`NOT IN` с `NULL` в списке возвращает 0 строк**: используй `NOT EXISTS` (уроки 2, 5).
3. **Без `ORDER BY` порядок строк не определён**, особенно с `LIMIT` (урок 1).
4. **Псевдоним из `SELECT` нельзя использовать в `WHERE`**: `WHERE` выполняется раньше (урок 1).
5. **`JOIN` «один-ко-многим» размножает строки**: суммы родителя после соединения завышены (урок 4).
6. **Условие на правую таблицу в `WHERE` превращает `LEFT JOIN` в `INNER`**: пиши его в `ON` (урок 4).
7. **Оконные функции нельзя использовать в `WHERE`**: оберни запрос в подзапрос или CTE (урок 6).
8. **Деньги в `float`**: `0.1 + 0.2 <> 0.3`; используй `numeric` (урок 2). Целочисленное деление усекает: `7 / 2 = 3`.
9. **Функция над колонкой отключает индекс** (`WHERE created_at::date = ...`), а на внешних ключах индексов нет по умолчанию (урок 10).
10. **`UPDATE`/`DELETE` без `WHERE` меняют всё**; ошибка внутри транзакции отменяет её до `ROLLBACK` (уроки 8, 11).

## Что осталось за рамками

Репликация и резервное копирование, роли и права (`GRANT`, row-level security), расширения (`pg_trgm`, `PostGIS`), полнотекстовый поиск (частично в [13-index-types-search.md](../exercises/13-index-types-search.md)), партиционирование ([14-partitioning-maintenance.md](../exercises/14-partitioning-maintenance.md)), настройка конфигурации, `VACUUM` и раздувание таблиц, логическая репликация. Подключение из .NET: пакет `Npgsql`, ORM — `Npgsql.EntityFrameworkCore.PostgreSQL`, микро-ORM — `Dapper`.

## Что дальше

После учебника переходи к тренировкам по темам: [exercises/](../README.md#тренировки-по-темам) (15 файлов, от оконных функций и планов до партиционирования и блокировок). Для собеседований начни с [10-interview-classics.md](../exercises/10-interview-classics.md).

## Как устроен учебник

Файлы `NN-тема.md` **генерируются** из шаблонов `src/NN-тема.in` скриптом `build.py`: он выполняет каждый SQL-блок на чистой базе `shop_ref` и подставляет настоящий результат. Правь шаблоны, а не готовые файлы. Как собрать:

```bash
docker exec learn-postgres psql -U admin -d postgres -c "CREATE DATABASE shop_ref"
docker exec -i learn-postgres psql -U admin -d shop_ref -q < database/init.sql
py -3.13 tutorial/build.py            # все уроки; можно указать фильтр: build.py 04 07
```

Директивы в шаблоне: `@@sql ... @@end` (SQL и результат), `@@sql nores` (запустить, но результат не показывать), `@@sql err` (ошибки допустимы и показываются). Сборка завершается ошибкой, если в обычном блоке встретилась `ERROR`.
