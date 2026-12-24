"""
РЕШЕНИЕ задачи 24. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: месяцы/годы, ISO 8601, локализация, отрицательные
значения.

Разбор.
  - Строгий разбор в два шага: fullmatch проверяет, что ВСЯ строка состоит из
    корректных частей (иначе "1h garbage 30m" молча дал бы 5400); findall
    затем достаёт части. Нельзя полагаться только на findall — он пропускает мусор.
  - Месяцы и годы не имеют фиксированной длины, поэтому в простых форматах их
    не поддерживают — это важная оговорка для интервьюера.
  - divmod(seconds, размер) с проходом от крупной единицы к мелкой —
    стандартный приём разбиения.
  - humanize берёт наибольшую единицу и округляет вниз; склонение
    «1 minute / 5 minutes» делается по числу.
  - Повтор единицы — вероятно, ошибка пользователя; лучше сообщить, чем молча
    сложить.

Что спрашивают дальше: datetime.timedelta, локализация, парсинг дат
dateutil/pendulum, часовые пояса и DST.
"""
import re

_UNITS = {"w": 604800, "d": 86400, "h": 3600, "m": 60, "s": 1}
_FULL = re.compile(r"\s*(?:\d+\s*[wdhms]\s*)+", re.IGNORECASE)
_PART = re.compile(r"(\d+)\s*([wdhms])", re.IGNORECASE)


def parse_duration(text):
    if not _FULL.fullmatch(text):
        raise ValueError(f"invalid duration: {text!r}")
    total = 0
    seen = set()
    for number, unit in _PART.findall(text):
        unit = unit.lower()
        if unit in seen:
            raise ValueError(f"duplicate unit: {unit}")
        seen.add(unit)
        total += int(number) * _UNITS[unit]
    return total


def format_duration(seconds, max_parts=None):
    if seconds < 0:
        raise ValueError("seconds must be >= 0")
    parts = []
    remaining = int(seconds)
    for unit, size in _UNITS.items():
        count, remaining = divmod(remaining, size)
        if count:
            parts.append(f"{count}{unit}")
    if max_parts is not None:
        parts = parts[:max_parts]
    return " ".join(parts) or "0s"


def humanize(seconds):
    if seconds < 5:
        return "just now"
    for name, size in (("day", 86400), ("hour", 3600), ("minute", 60), ("second", 1)):
        count = int(seconds // size)
        if count >= 1:
            return f"{count} {name}{'' if count == 1 else 's'} ago"
    return "just now"
