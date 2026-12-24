"""Урок 12. Декораторы и менеджеры контекста.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l12_decorators
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l12_decorators
"""


def call_counter(fn):
    """Декоратор: считает вызовы в атрибуте обёртки `calls` (начиная с 0).

    Вызов засчитывается и тогда, когда fn бросает исключение. Сохраняет __name__ и __doc__
    (functools.wraps), пробрасывает *args/**kwargs и возвращает результат fn.
    """
    raise NotImplementedError


def memoize(fn):
    """Декоратор: кэширует результаты по аргументам (позиционным и именованным).

    * повторный вызов с теми же аргументами не вызывает fn;
    * у обёртки есть словарь `cache` и метод `cache_clear()`;
    * f(1, 2) и f(1, b=2) — разные ключи, это допустимо;
    * результат None тоже кэшируется;
    * неhashable аргументы -> TypeError (как у functools.cache).
    """
    raise NotImplementedError


def retry(attempts=3, exceptions=(Exception,)):
    """Фабрика декораторов: повторять вызов при исключениях из `exceptions`.

    @retry(attempts=3) — до 3 вызовов; после последней неудачи бросить ПОСЛЕДНЮЮ ошибку;
    исключения не из списка не перехватываются. attempts < 1 -> ValueError при создании декоратора.
    Сохраняет __name__.
    """
    raise NotImplementedError


def once(fn):
    """Декоратор: fn выполняется только при первом вызове, дальше возвращается первый результат
    (в том числе None) независимо от аргументов.
    """
    raise NotImplementedError


class Transaction:
    """Менеджер контекста-«транзакция» над словарём.

    `with Transaction(store) as tx:` — на входе делает снимок store (копию), возвращает сам словарь
    store; если внутри блока возникло исключение, на выходе store возвращается к снимку
    (меняется НА МЕСТЕ: тот же объект), а исключение пробрасывается дальше. Без исключения
    изменения остаются.
    """

    def __init__(self, store):
        raise NotImplementedError

    def __enter__(self):
        raise NotImplementedError

    def __exit__(self, exc_type, exc, tb):
        raise NotImplementedError


def captured_log(log, name):
    """Менеджер контекста (генератор с @contextmanager): добавляет в список log строку
    f"enter {name}" при входе и f"exit {name}" при выходе — и при нормальном завершении,
    и при исключении (исключение пробрасывается). Значением `as` служит log.
    """
    raise NotImplementedError


def suppress_errors(*types):
    """Менеджер контекста: подавляет исключения указанных типов (и их подклассов), остальные
    пробрасывает. Без аргументов не подавляет ничего. Реализуй сам, без contextlib.suppress.
    """
    raise NotImplementedError
