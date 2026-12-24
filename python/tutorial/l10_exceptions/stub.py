"""Урок 10. Исключения.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l10_exceptions
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l10_exceptions
"""


class AppError(Exception):
    """Готовый общий базовый класс ошибок приложения."""


class ValidationError(AppError):
    """Готовая ошибка валидации входных данных."""


class NotFoundError(AppError):
    """Готовая ошибка «не найдено»; хранит, что искали, в атрибуте what."""

    def __init__(self, what):
        super().__init__(f"{what} not found")
        self.what = what


def parse_age(text):
    """Строку -> возраст (int) от 0 до 150 включительно. Пробелы по краям игнорируются.

    * пустая строка (после обрезки) -> ValidationError("empty");
    * не целое число -> ValidationError("not a number"), причина (`__cause__`) — исходный
      ValueError (raise ... from e);
    * вне диапазона -> ValidationError("out of range").
    """
    raise NotImplementedError


def find_user(users, user_id):
    """Вернуть users[user_id]; если ключа нет -> NotFoundError(user_id). Используй try/except KeyError."""
    raise NotImplementedError


def safe_int(text, default=None):
    """int(text) или default, если text не разбирается как целое. Нестрока (None, список) -> тоже default."""
    raise NotImplementedError


def run_all(tasks):
    """Выполнить функции без аргументов по порядку и не прерываться на ошибках.

    Вернуть кортеж (results, errors): results — результаты успешных вызовов, errors — пойманные
    исключения (экземпляры), оба списка в порядке выполнения. Ловить `Exception`, а не BaseException
    (KeyboardInterrupt, SystemExit должны проходить наружу).
    """
    raise NotImplementedError


def retry(fn, attempts, exceptions=(Exception,)):
    """Вызвать fn() до attempts раз и вернуть результат первого успешного вызова.

    * исключения из `exceptions` -> следующая попытка; после последней неудачи перебросить ПОСЛЕДНЕЕ;
    * любое другое исключение сразу уходит наружу, без повторов;
    * attempts < 1 -> ValueError (до вызова fn).
    """
    raise NotImplementedError


def with_cleanup(action, cleanup):
    """Вызвать action() и вернуть результат; cleanup() вызывается ВСЕГДА после action
    (и при успехе, и при исключении), исключение action пробрасывается наружу. Подсказка: finally.
    """
    raise NotImplementedError
