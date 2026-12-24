"""
Задача 32: сериализация в JSON своих типов

Контекст. API должно отдавать dataclass, datetime, Decimal, множества и Enum, а
принимать их обратно. Стандартный json так не умеет.

Требования:
  1. dumps(obj, **kwargs) -> str: как json.dumps, но дополнительно:
       datetime -> ISO-строка; date -> ISO-строка; Decimal -> СТРОКА ("10.50",
       чтобы не терять точность); set/frozenset -> отсортированный список
       (если элементы несравнимы — список в порядке repr); dataclass -> dict его
       полей (рекурсивно); Enum -> value; bytes -> base64-строка;
       pathlib.Path -> str; объект с методом to_json() -> результат метода;
       остальное -> TypeError с названием типа: "Object of type X is not serializable".
     Ключи словарей сортируются (детерминированный вывод), ensure_ascii=False
     по умолчанию (кириллица как есть).
  2. loads_event(text) -> Event: разбор строки '{"type": "...", "at": "ISO",
     "amount": "12.30", "tags": [...]}' в dataclass Event(type: str, at: datetime,
     amount: Decimal, tags: tuple[str, ...]). Отсутствие обязательного поля
     type/at -> ValueError с именем поля; amount по умолчанию Decimal("0"),
     tags по умолчанию (); лишние поля игнорируются; некорректный JSON или
     неверная дата -> ValueError.
  3. round trip: loads_event(dumps(event)) == event для Event.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Часовые пояса? Versioning схемы?
    pydantic вместо ручного кода?)
  - Что делает параметр default= у json.dumps и в каком случае он вызывается?
  - Почему Decimal сериализуют строкой?
  - Как избежать бесконечной рекурсии при циклических ссылках?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t32

Подсказки:
  1. def _default(o): последовательность isinstance-проверок; в конце raise TypeError.
  2. dataclasses.asdict рекурсивно превращает dataclass в dict (но не знает о Decimal).
"""
from dataclasses import dataclass
from datetime import datetime
from decimal import Decimal


@dataclass(frozen=True)
class Event:
    type: str
    at: datetime
    amount: Decimal = Decimal("0")
    tags: tuple = ()


def dumps(obj, **kwargs):
    raise NotImplementedError


def loads_event(text):
    raise NotImplementedError
