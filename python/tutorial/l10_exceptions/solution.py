"""Решение урока 10.

Разбор:
  * parse_age: `int()` бросает ValueError на мусоре; `raise ValidationError(...) from e`
    сохраняет причину. Проверка диапазона идёт после разбора.
  * find_user: EAFP: пробуем обратиться по ключу и превращаем KeyError в доменную ошибку.
  * safe_int: int(None) и int([]) бросают TypeError, поэтому ловим оба типа.
  * run_all: `except Exception` оставляет KeyboardInterrupt и SystemExit в покое.
  * retry: сохраняем последнее исключение и пробрасываем после цикла (`raise last`).
    Исключения вне списка не перехватываются вообще, поэтому выходят сразу.
  * with_cleanup: try/finally гарантирует очистку, а исключение из action продолжает подниматься.
"""


class AppError(Exception):
    pass


class ValidationError(AppError):
    pass


class NotFoundError(AppError):
    def __init__(self, what):
        super().__init__(f"{what} not found")
        self.what = what


def parse_age(text):
    text = text.strip()
    if not text:
        raise ValidationError("empty")
    try:
        age = int(text)
    except ValueError as e:
        raise ValidationError("not a number") from e
    if not 0 <= age <= 150:
        raise ValidationError("out of range")
    return age


def find_user(users, user_id):
    try:
        return users[user_id]
    except KeyError:
        raise NotFoundError(user_id) from None


def safe_int(text, default=None):
    try:
        return int(text)
    except (ValueError, TypeError):
        return default


def run_all(tasks):
    results, errors = [], []
    for task in tasks:
        try:
            results.append(task())
        except Exception as e:
            errors.append(e)
    return results, errors


def retry(fn, attempts, exceptions=(Exception,)):
    if attempts < 1:
        raise ValueError("attempts must be >= 1")
    last = None
    for _ in range(attempts):
        try:
            return fn()
        except exceptions as e:
            last = e
    raise last


def with_cleanup(action, cleanup):
    try:
        return action()
    finally:
        cleanup()
