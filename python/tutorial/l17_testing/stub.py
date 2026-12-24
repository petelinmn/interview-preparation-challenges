"""Урок 17. Тестирование и внедрение зависимостей.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l17_testing
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l17_testing
"""


def greet_user(get_user, user_id):
    """Приветствие по пользователю: get_user(user_id) возвращает словарь {"name": ...} или None.

    Есть пользователь -> "Hello, <name>"; None -> "Hello, stranger". get_user вызывается ровно один раз
    с user_id; исключения get_user не перехватываются.
    """
    raise NotImplementedError


class ReportService:
    """Рассылка ежедневных отчётов. Зависимости передаются снаружи (их в тестах заменяют моками):

    * repo.get(user_id) -> {"email": ...} или None;
    * mailer.send(to=..., subject=...) — именно именованные аргументы;
    * clock() -> datetime ("сейчас").
    """

    def __init__(self, repo, mailer, clock):
        raise NotImplementedError

    def send_daily(self, user_ids):
        """Отправить каждому пользователю письмо с темой f"Report {дата в формате YYYY-MM-DD}".

        * clock вызывается РОВНО ОДИН раз за вызов send_daily;
        * пользователь не найден (repo.get -> None) -> пропустить: не письмо, не ошибка;
        * mailer.send бросил Exception -> id пользователя попадает в список неудач, обработка продолжается;
        * возвращает кортеж (сколько писем отправлено, список id с ошибкой отправки в порядке обработки).
        """
        raise NotImplementedError


def load_port(environ=None):
    """Порт из переменной APP_PORT (environ по умолчанию os.environ — читать ПРИ ВЫЗОВЕ).

    Нет переменной -> 8080. Значение не целое или вне 1..65535 -> ValueError.
    """
    raise NotImplementedError


def parse_cli(argv):
    """Разобрать аргументы командной строки с помощью argparse.

    Позиционный `name`; `--qty N` (целое >= 1, по умолчанию 1); `-v/--verbose` (флаг);
    `--tag T` (можно несколько раз -> список, по умолчанию []).
    Возвращает словарь {"name": ..., "qty": ..., "verbose": ..., "tags": [...]}.
    Любая ошибка разбора -> ValueError (а не SystemExit и не вывод в stderr): подклассируй
    ArgumentParser и переопредели error(). Каждый вызов даёт независимый список tags.
    """
    raise NotImplementedError
