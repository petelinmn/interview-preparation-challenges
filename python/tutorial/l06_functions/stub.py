"""Урок 6. Функции.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l06_functions
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l06_functions
"""


def make_adder(n):
    """Вернуть функцию, прибавляющую n: make_adder(3)(4) == 7."""
    raise NotImplementedError


def make_counter():
    """Вернуть функцию-счётчик: каждый вызов даёт 1, 2, 3, ...
    У каждого счётчика своё независимое состояние. Подсказка: nonlocal.
    """
    raise NotImplementedError


def compose(*fns):
    """Композиция слева направо: compose(f, g, h)(x) == h(g(f(x))).

    Без аргументов — тождественная функция (возвращает свой аргумент).
    """
    raise NotImplementedError


def total(*nums, start=0):
    """Сумма любого числа аргументов плюс именованное начальное значение:
    total(1, 2, 3) == 6, total(1, 2, start=10) == 13, total() == 0.
    """
    raise NotImplementedError


def build_url(base, *path, **params):
    """Собрать URL: base, сегменты пути через "/", параметры через "?" и "&" в порядке передачи.

    build_url("http://x.com", "a", "b", page=2, q="hi") == "http://x.com/a/b?page=2&q=hi".
    Без пути и параметров вернуть base как есть. Лишние "/" на краях сегментов и base убрать
    (build_url("http://x.com/", "/a/") == "http://x.com/a"). Значения параметров — str().
    """
    raise NotImplementedError


def append_to(item, target=None):
    """Добавить item в конец target и вернуть его. Если target не передан — начать НОВЫЙ список
    при каждом вызове (не повторять классическую ловушку со значением по умолчанию []).
    """
    raise NotImplementedError


def apply_n(f, n, x):
    """Применить f к x ровно n раз: apply_n(lambda v: v * 2, 3, 1) == 8; n == 0 -> x."""
    raise NotImplementedError
