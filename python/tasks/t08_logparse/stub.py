"""
Задача 8: разбор логов и регулярные выражения

Контекст. Сервис пишет строки вида
    2024-05-01T12:30:05 ERROR [payments] Card declined (code=402)
Нужно разобрать их и построить сводку.

Требования:
  1. parse_line(line) -> LogEntry | None. LogEntry — неизменяемая dataclass
     (frozen): time (datetime), level (str в верхнем регистре), component (str),
     message (str). Формат: ISO-время, пробел, уровень (буквы), пробел,
     [компонент], пробел, сообщение (до конца, без пробелов по краям).
     Некорректная строка (в т.ч. невалидная дата вроде 2024-13-01) -> None.
  2. summarize(lines) -> dict: {"total": число разобранных строк, "invalid": число
     неразобранных непустых строк, "by_level": {УРОВЕНЬ: количество},
     "top_components": [(компонент, число ERROR), ...] не более 3, по убыванию,
     при равенстве по имени}. Пустые строки не считаются никак.
  3. errors_between(entries, start, end) -> list[LogEntry]: записи уровня ERROR
     с start <= time < end, по возрастанию времени (сортировка устойчивая).

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Размер лога, многострочные записи,
    часовые пояса?)
  - re.compile на уровне модуля или в функции? Именованные группы?
  - Чем match отличается от search и fullmatch?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t08

Подсказки:
  1. (?P<time>\\S+) (?P<level>[A-Za-z]+) \\[(?P<component>[^\\]]+)\\] (?P<message>.*)
  2. datetime.fromisoformat бросает ValueError на мусор.
"""
from dataclasses import dataclass
from datetime import datetime


@dataclass(frozen=True)
class LogEntry:
    time: datetime
    level: str
    component: str
    message: str


def parse_line(line):
    raise NotImplementedError


def summarize(lines):
    raise NotImplementedError


def errors_between(entries, start, end):
    raise NotImplementedError
