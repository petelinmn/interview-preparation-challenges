"""
РЕШЕНИЕ задачи 22. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: конкурентный доступ (WAL, по соединению на поток),
ORM, пулы, формат времени.

Разбор.
  - Параметры (?) передаются драйверу отдельно от текста запроса, поэтому
    значение «'; DROP TABLE tasks; --» остаётся данными. Динамические части
    запроса (набор условий) собираем из ФИКСИРОВАННЫХ фрагментов, а значения
    — только параметрами.
  - `with con:` — транзакция: commit при успехе, rollback при исключении. Для
    add_many это даёт атомарность: если третья вставка упала, первые две
    откатываются.
  - Валидацию делаем ДО обращения к БД, чтобы пустой title не тратил
    AUTOINCREMENT-значение (откат в sqlite не возвращает счётчик в таблицах
    с AUTOINCREMENT).
  - Миграции версионируются: schema_version хранит применённую версию;
    migrate() выполняет только недостающие шаги. ALTER TABLE ADD COLUMN в SQLite
    не идемпотентен, поэтому защита — по номеру версии.
  - row_factory = sqlite3.Row даёт доступ по имени столбца; dict(row) — для
    возврата простых данных.
  - Время вводим через clock — детерминированные тесты.

Что спрашивают дальше: индексы и EXPLAIN QUERY PLAN, N+1, оптимистичные
блокировки, чем SQLite отличается от серверных СУБД.
"""
import sqlite3
from datetime import datetime, timezone


class TaskRepository:
    def __init__(self, path=":memory:", clock=None):
        self._clock = clock or (lambda: datetime.now(timezone.utc))
        self._con = sqlite3.connect(path)
        self._con.row_factory = sqlite3.Row
        with self._con:
            self._con.execute(
                "CREATE TABLE IF NOT EXISTS tasks ("
                "id INTEGER PRIMARY KEY AUTOINCREMENT, title TEXT NOT NULL, "
                "done INTEGER NOT NULL DEFAULT 0, priority INTEGER NOT NULL DEFAULT 0, "
                "created_at TEXT NOT NULL)"
            )
            self._con.execute("CREATE TABLE IF NOT EXISTS schema_version (version INTEGER NOT NULL)")
            if self._con.execute("SELECT COUNT(*) FROM schema_version").fetchone()[0] == 0:
                self._con.execute("INSERT INTO schema_version VALUES (1)")

    def _version(self):
        return self._con.execute("SELECT version FROM schema_version").fetchone()[0]

    def migrate(self):
        with self._con:
            if self._version() < 2:
                self._con.execute("ALTER TABLE tasks ADD COLUMN tag TEXT")
                self._con.execute("UPDATE schema_version SET version = 2")

    def _insert(self, title, priority, tag):
        if not isinstance(title, str) or not title.strip():
            raise ValueError("title must not be empty")
        columns = "title, priority, created_at"
        values = [title.strip(), priority, self._clock().isoformat()]
        if tag is not None:
            columns += ", tag"
            values.append(tag)
        marks = ", ".join("?" for _ in values)
        cursor = self._con.execute(f"INSERT INTO tasks ({columns}) VALUES ({marks})", values)
        return cursor.lastrowid

    def add(self, title, priority=0, tag=None):
        with self._con:
            return self._insert(title, priority, tag)

    def add_many(self, titles):
        titles = list(titles)
        for title in titles:
            if not isinstance(title, str) or not title.strip():
                raise ValueError("title must not be empty")
        with self._con:
            return [self._insert(title, 0, None) for title in titles]

    def get(self, task_id):
        row = self._con.execute("SELECT * FROM tasks WHERE id = ?", (task_id,)).fetchone()
        return dict(row) if row else None

    def complete(self, task_id):
        with self._con:
            cursor = self._con.execute("UPDATE tasks SET done = 1 WHERE id = ?", (task_id,))
        return cursor.rowcount > 0

    def list(self, done=None, tag=None, limit=None):
        conditions, params = [], []
        if done is not None:
            conditions.append("done = ?")
            params.append(1 if done else 0)
        if tag is not None:
            conditions.append("tag = ?")
            params.append(tag)
        sql = "SELECT * FROM tasks"
        if conditions:
            sql += " WHERE " + " AND ".join(conditions)
        sql += " ORDER BY priority DESC, id ASC"
        if limit is not None:
            sql += " LIMIT ?"
            params.append(limit)
        return [dict(row) for row in self._con.execute(sql, params)]

    def close(self):
        self._con.close()

    def __enter__(self):
        return self

    def __exit__(self, *exc):
        self.close()
        return False
