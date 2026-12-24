"""
РЕШЕНИЕ задачи 8. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: размер лога (потоково, не читая всё), часовые пояса,
многострочные трассировки.

Разбор.
  - Регулярка компилируется один раз на уровне модуля; именованные группы
    читаются лучше номеров. fullmatch гарантирует, что мусор в конце не
    пройдёт.
  - Валидация даты — через datetime.fromisoformat: регулярка проверяет форму,
    календарь проверяет datetime (месяц 13 даст ValueError -> None).
  - frozen=True делает запись хэшируемой и неизменяемой.
  - top_components: sorted по (-счётчик, имя) даёт детерминированный порядок.
  - sorted устойчива: записи с одним временем сохраняют исходный порядок.

Что спрашивают дальше: потоковая обработка гигабайтных файлов (генератор по
файлу), агрегирование по окнам времени, ленивое чтение gzip.
"""
import re
from collections import Counter
from dataclasses import dataclass
from datetime import datetime

_LINE = re.compile(r"(?P<time>\S+) (?P<level>[A-Za-z]+) \[(?P<component>[^\]]+)\] (?P<message>.*)")


@dataclass(frozen=True)
class LogEntry:
    time: datetime
    level: str
    component: str
    message: str


def parse_line(line):
    match = _LINE.fullmatch(line.strip())
    if match is None:
        return None
    try:
        time = datetime.fromisoformat(match["time"])
    except ValueError:
        return None
    return LogEntry(time, match["level"].upper(), match["component"], match["message"].strip())


def summarize(lines):
    total = invalid = 0
    levels = Counter()
    errors = Counter()
    for line in lines:
        if not line.strip():
            continue
        entry = parse_line(line)
        if entry is None:
            invalid += 1
            continue
        total += 1
        levels[entry.level] += 1
        if entry.level == "ERROR":
            errors[entry.component] += 1
    top = sorted(errors.items(), key=lambda item: (-item[1], item[0]))[:3]
    return {"total": total, "invalid": invalid, "by_level": dict(levels), "top_components": top}


def errors_between(entries, start, end):
    selected = [e for e in entries if e.level == "ERROR" and start <= e.time < end]
    return sorted(selected, key=lambda e: e.time)
