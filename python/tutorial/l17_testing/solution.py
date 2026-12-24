"""Решение урока 17.

Разбор:
  * greet_user: зависимость — параметр-функция, поэтому тест подставляет Mock без patch.
  * ReportService: часы вызываются один раз перед циклом; повторное чтение времени между письмами
    дало бы разные темы около полуночи. mailer.send вызываем с именованными аргументами —
    так assert_any_call(to=..., subject=...) в тестах однозначен.
  * load_port: окружение читаем в момент вызова (а не при импорте), иначе patch.dict не сработает.
    int() принимает пробелы и знак: проверяем диапазон отдельно.
  * parse_cli: error() у ArgumentParser по умолчанию печатает и вызывает sys.exit(2), поэтому
    наследник превращает ошибку в ValueError. Тип `_positive` бросает ArgumentTypeError.
    default=None + `or []` исключает общий изменяемый список между вызовами.
"""
import argparse
import os


def greet_user(get_user, user_id):
    user = get_user(user_id)
    if user is None:
        return "Hello, stranger"
    return f"Hello, {user['name']}"


class ReportService:
    def __init__(self, repo, mailer, clock):
        self._repo = repo
        self._mailer = mailer
        self._clock = clock

    def send_daily(self, user_ids):
        subject = f"Report {self._clock().date().isoformat()}"
        sent = 0
        failed = []
        for user_id in user_ids:
            user = self._repo.get(user_id)
            if user is None:
                continue
            try:
                self._mailer.send(to=user["email"], subject=subject)
            except Exception:
                failed.append(user_id)
            else:
                sent += 1
        return sent, failed


def load_port(environ=None):
    env = os.environ if environ is None else environ
    text = env.get("APP_PORT")
    if text is None:
        return 8080
    try:
        port = int(text)
    except ValueError:
        raise ValueError(f"APP_PORT is not an integer: {text!r}") from None
    if not 1 <= port <= 65535:
        raise ValueError(f"APP_PORT out of range: {port}")
    return port


class _QuietParser(argparse.ArgumentParser):
    def error(self, message):
        raise ValueError(message)


def _positive(text):
    value = int(text)
    if value < 1:
        raise argparse.ArgumentTypeError("must be >= 1")
    return value


def parse_cli(argv):
    parser = _QuietParser(prog="inventory", add_help=False)
    parser.add_argument("name")
    parser.add_argument("--qty", type=_positive, default=1)
    parser.add_argument("-v", "--verbose", action="store_true")
    parser.add_argument("--tag", action="append", default=None)
    ns = parser.parse_args(argv)
    return {"name": ns.name, "qty": ns.qty, "verbose": ns.verbose, "tags": ns.tag or []}
