"""Урок 15. Дата, время и регулярные выражения.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l15_datetime_regex
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l15_datetime_regex
"""


def parse_date(text):
    """Разобрать СТРОГО формат "YYYY-MM-DD" (ровно 4+2+2 цифры через дефис) в datetime.date.

    Неверный формат или несуществующая дата ("2024-02-30", "20240501", "2024-5-1", " 2024-05-01")
    -> None. Подсказка: date.fromisoformat принимает больше форматов, чем нужно, поэтому сначала
    re.fullmatch.
    """
    raise NotImplementedError


def days_between(a, b):
    """Число дней от даты a до даты b (знаковое: b позже -> положительное). Обе — строки "YYYY-MM-DD".
    Любая строка неверна -> ValueError.
    """
    raise NotImplementedError


def age_on(birth, today):
    """Полных лет на дату today. birth и today — объекты date. birth > today -> ValueError.

    День рождения 29 февраля в невисокосный год считается наступившим 1 марта (естественное
    следствие сравнения (месяц, день)). Возраст не зависит от текущих часов: today передаётся явно.
    """
    raise NotImplementedError


def add_workdays(d, n):
    """Дата через n рабочих дней (пн-пт) после даты d (объект date); выходные пропускаются, праздников нет.

    n == 0 -> d (даже если это выходной). n < 0 -> ValueError. Суббота + 1 рабочий день -> понедельник.
    """
    raise NotImplementedError


def format_duration(seconds):
    """Секунды -> "1h 02m 05s", без нулевых старших единиц: 3725 -> "1h 02m 05s", 125 -> "2m 05s",
    5 -> "5s", 0 -> "0s", 3600 -> "1h 00m 00s". Отрицательные -> ValueError.
    """
    raise NotImplementedError


def extract_emails(text):
    """Все email-адреса из текста в порядке появления (без дедупликации), как есть.

    Простой шаблон: локальная часть из букв, цифр и символов "._+-", затем "@", затем домен из
    меток (буквы, цифры, "-"), разделённых точками, минимум одна точка. Знаки препинания после адреса
    ("a@b.com.") в адрес не входят.
    """
    raise NotImplementedError


def parse_log_line(line):
    """Разобрать строку лога "2024-05-01 12:30:45 ERROR [auth] Login failed: bob".

    Возвращает словарь с ключами date, time, level, component, message (все строки) или None, если
    строка не подходит. Уровни: DEBUG, INFO, WARNING, ERROR. Сообщение — всё остаток строки
    (может содержать пробелы и скобки), непустое.
    """
    raise NotImplementedError


def normalize_phone(text):
    """Привести телефон к виду "+7XXXXXXXXXX" (российский формат) или вернуть None.

    Из строки берутся только цифры. 11 цифр, первая 7 или 8 -> "+7" + последние 10; ровно 10 цифр ->
    "+7" + они; иначе None. normalize_phone("8 (912) 345-67-89") == "+79123456789".
    """
    raise NotImplementedError
