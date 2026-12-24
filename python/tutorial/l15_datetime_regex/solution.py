"""Решение урока 15.

Разбор:
  * parse_date: fromisoformat принимает больше, чем нужно, поэтому формат проверяем fullmatch'ем;
    ValueError от несуществующей даты превращаем в None.
  * days_between: используем parse_date и бросаем ValueError сами.
  * age_on: разность годов минус 1, если день рождения в этом году ещё не наступил; сравнение
    кортежей (месяц, день) работает и для 29 февраля.
  * add_workdays: шагаем по одному дню и считаем только будни (weekday() < 5).
  * format_duration: divmod дважды; формат зависит от наличия часов/минут.
  * extract_emails: findall с НЕзахватывающей группой для меток домена, иначе findall вернул бы
    только группы.
  * parse_log_line: именованные группы + groupdict; `.+` для сообщения требует хотя бы 1 символ.
  * normalize_phone: re.sub с шаблоном «не цифра» оставляет только цифры.
"""
import re
from datetime import date, timedelta

_DATE_RE = re.compile(r"\d{4}-\d{2}-\d{2}")
_EMAIL_RE = re.compile(r"[A-Za-z0-9._+-]+@[A-Za-z0-9-]+(?:\.[A-Za-z0-9-]+)+")
_LOG_RE = re.compile(
    r"(?P<date>\d{4}-\d{2}-\d{2}) (?P<time>\d{2}:\d{2}:\d{2}) "
    r"(?P<level>DEBUG|INFO|WARNING|ERROR) \[(?P<component>[^\]]+)\] (?P<message>.+)"
)


def parse_date(text):
    if not _DATE_RE.fullmatch(text):
        return None
    try:
        return date.fromisoformat(text)
    except ValueError:
        return None


def days_between(a, b):
    da, db = parse_date(a), parse_date(b)
    if da is None or db is None:
        raise ValueError("expected YYYY-MM-DD")
    return (db - da).days


def age_on(birth, today):
    if birth > today:
        raise ValueError("birth is in the future")
    before_birthday = (today.month, today.day) < (birth.month, birth.day)
    return today.year - birth.year - before_birthday


def add_workdays(d, n):
    if n < 0:
        raise ValueError("n must be >= 0")
    while n > 0:
        d += timedelta(days=1)
        if d.weekday() < 5:
            n -= 1
    return d


def format_duration(seconds):
    if seconds < 0:
        raise ValueError("seconds must be >= 0")
    minutes, sec = divmod(seconds, 60)
    hours, minutes = divmod(minutes, 60)
    if hours:
        return f"{hours}h {minutes:02d}m {sec:02d}s"
    if minutes:
        return f"{minutes}m {sec:02d}s"
    return f"{sec}s"


def extract_emails(text):
    return _EMAIL_RE.findall(text)


def parse_log_line(line):
    m = _LOG_RE.fullmatch(line)
    return m.groupdict() if m else None


def normalize_phone(text):
    digits = re.sub(r"\D", "", text)
    if len(digits) == 11 and digits[0] in "78":
        return "+7" + digits[1:]
    if len(digits) == 10:
        return "+7" + digits
    return None
