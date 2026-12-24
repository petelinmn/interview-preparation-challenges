"""
Задача 24: разбор и форматирование длительностей

Контекст. Пользователи вводят "1h30m", "2d 4h", "90s". Нужно разбирать это в
секунды и красиво показывать обратно.

Требования:
  1. parse_duration(text) -> int секунд. Единицы: w (7d), d (24h), h, m, s.
     Допускаются несколько частей в любом порядке и пробелы между ними:
     "1h30m", "1h 30m", "2d4h", "90s". Регистр букв не важен. Число — целое
     без знака. Голое число без единицы ("90") — ValueError. Повтор единицы
     ("1h 2h") — ValueError. Пустая строка / мусор / отрицательные /
     дробные ("1.5h") — ValueError.
  2. format_duration(seconds, max_parts=None) -> str: "1h 30m 5s". Нулевые
     части пропускаются; 0 -> "0s". Отрицательные -> ValueError. max_parts
     ограничивает число частей, отбрасывая младшие ("2d 4h 30m" при
     max_parts=2 -> "2d 4h"). Недели используются: 8 дней -> "1w 1d".
  3. humanize(seconds) -> str: "just now" (< 5с), "42 seconds ago",
     "1 minute ago", "5 minutes ago", "1 hour ago", "3 hours ago", "1 day ago",
     "2 days ago" — берётся наибольшая единица из s, m, h, d, при округлении
     вниз; единственное число без "s" на конце.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Месяцы и годы — они разной длины;
    ISO 8601 PT1H30M? datetime.timedelta?)
  - re.fullmatch и повторяющиеся группы; findall для частей.
  - divmod для разбиения секунд.

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t24

Подсказки:
  1. Проверка всей строки: re.fullmatch(r"(\\s*\\d+\\s*[wdhms])+\\s*", text, re.I).
  2. Затем re.findall(r"(\\d+)\\s*([wdhms])", text, re.I).
"""


def parse_duration(text):
    raise NotImplementedError


def format_duration(seconds, max_parts=None):
    raise NotImplementedError


def humanize(seconds):
    raise NotImplementedError
