"""Урок 11. Итераторы и генераторы.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l11_generators
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l11_generators
Все функции, кроме take, — ГЕНЕРАТОРЫ (содержат yield) и должны работать лениво:
не читать вход целиком и подходить для бесконечных последовательностей.
"""


def fib():
    """Бесконечный генератор чисел Фибоначчи: 0, 1, 1, 2, 3, 5, 8, ..."""
    raise NotImplementedError


def take(n, iterable):
    """Первые n элементов итерируемого объекта списком (меньше, если элементов меньше).
    n <= 0 -> []. Не потреблять больше n элементов. Подсказка: itertools.islice.
    """
    raise NotImplementedError


def chunked(iterable, n):
    """Ленивая разбивка на списки по n элементов (последний может быть короче).

    list(chunked("abcde", 2)) == [["a", "b"], ["c", "d"], ["e"]]. Работает с бесконечными
    итерируемыми: next(chunked(itertools.count(), 3)) == [0, 1, 2].
    n <= 0 -> ValueError (при первом обращении к генератору допустимо).
    """
    raise NotImplementedError


def windowed(iterable, n):
    """Скользящие окна как кортежи: list(windowed([1, 2, 3, 4], 3)) == [(1, 2, 3), (2, 3, 4)].

    Элементов меньше n -> ничего. n <= 0 -> ValueError. Хранить только текущее окно
    (collections.deque(maxlen=n)).
    """
    raise NotImplementedError


def flatten(nested):
    """Рекурсивно «расплющить» вложенные списки и кортежи любой глубины, лениво.

    list(flatten([1, [2, [3, (4,)]], 5])) == [1, 2, 3, 4, 5]. Строки и bytes НЕ раскрываются:
    list(flatten(["ab", ["c"]])) == ["ab", "c"]. Подсказка: yield from.
    """
    raise NotImplementedError


def interleave(*iterables):
    """Чередовать элементы нескольких итерируемых по кругу, пока не исчерпаются ВСЕ:
    list(interleave([1, 2, 3], "ab")) == [1, "a", 2, "b", 3]. Без аргументов -> пусто.
    """
    raise NotImplementedError


class Countdown:
    """Класс-итератор: Countdown(3) даёт 3, 2, 1 и останавливается.

    Реализуй __init__(start), __iter__ (возвращает self) и __next__ (StopIteration в конце).
    Отрицательный и нулевой start -> пустая последовательность.
    """

    def __init__(self, start):
        raise NotImplementedError

    def __iter__(self):
        raise NotImplementedError

    def __next__(self):
        raise NotImplementedError
