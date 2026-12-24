"""
Задача 22: работа с БД (sqlite3) — репозиторий

Контекст. Нужен слой доступа к данным над SQLite без ORM: параметризованные
запросы, транзакции, миграции.

Требования (TaskRepository):
  1. TaskRepository(path=":memory:"): создаёт таблицу tasks(id INTEGER PRIMARY
     KEY AUTOINCREMENT, title TEXT NOT NULL, done INTEGER NOT NULL DEFAULT 0,
     priority INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL) если её нет.
     Таблица schema_version хранит номер миграции; при создании = 1.
     migrate() применяет недостающие миграции: версия 2 добавляет столбец
     tag TEXT (NULL допустим); повторный вызов ничего не ломает.
  2. add(title, priority=0, tag=None) -> int: id новой задачи; пустой title ->
     ValueError; created_at — ISO-строка UTC, время берётся из clock
     (параметр конструктора, по умолчанию datetime.now(timezone.utc)).
  3. get(id) -> dict | None, complete(id) -> bool (False, если нет такой),
     list(done=None, tag=None, limit=None) -> list[dict]: сортировка по
     priority DESC, id ASC; фильтры необязательны.
  4. add_many(titles) -> list[int]: атомарно — если любой title некорректен,
     не добавляется ни один (используй транзакцию, не частичный успех).
  5. Все значения попадают в SQL ТОЛЬКО через параметры (?), никакой
     конкатенации строк (SQL-инъекции!). Исключение: имя столбца сортировки
     не принимаем от пользователя.
  6. close(), поддержка with.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Конкурентность и WAL? Пул соединений?
    ORM — SQLAlchemy вместо ручного SQL?)
  - Что делает `with connection:` (commit/rollback)?
  - Почему f-строки в SQL — уязвимость? Как проверить это тестом?
  - Для чего row_factory = sqlite3.Row?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t22

Подсказки:
  1. con.row_factory = sqlite3.Row; dict(row).
  2. Динамические фильтры: список условий с "?" и список параметров.
"""
import sqlite3  # noqa: F401
from datetime import datetime, timezone  # noqa: F401


class TaskRepository:
    def __init__(self, path=":memory:", clock=None):
        raise NotImplementedError
