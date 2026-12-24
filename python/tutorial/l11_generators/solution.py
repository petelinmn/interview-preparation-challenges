"""Решение урока 11.

Разбор:
  * fib: пара (a, b) обновляется на каждом шаге; бесконечный цикл допустим, потому что
    генератор отдаёт значения по одному.
  * take: islice читает ровно n элементов и не трогает остальные.
  * chunked: islice(it, n) вытаскивает очередную порцию из ОДНОГО итератора; пустая порция
    означает конец. Проверка n идёт внутри генератора, то есть лениво.
  * windowed: deque с maxlen сама выталкивает старый элемент; окно отдаём как tuple,
    когда оно заполнено.
  * flatten: yield from для рекурсии; строки исключаем явно (иначе бесконечная рекурсия:
    строка из одного символа состоит из самой себя).
  * interleave: список живых итераторов, обходим по кругу и выбрасываем исчерпанные.
  * Countdown: состояние в атрибуте, __iter__ возвращает self, __next__ бросает StopIteration.
"""
from collections import deque
from itertools import islice


def fib():
    a, b = 0, 1
    while True:
        yield a
        a, b = b, a + b


def take(n, iterable):
    if n <= 0:
        return []
    return list(islice(iterable, n))


def chunked(iterable, n):
    if n <= 0:
        raise ValueError("n must be positive")
    it = iter(iterable)
    while chunk := list(islice(it, n)):
        yield chunk


def windowed(iterable, n):
    if n <= 0:
        raise ValueError("n must be positive")
    window = deque(maxlen=n)
    for x in iterable:
        window.append(x)
        if len(window) == n:
            yield tuple(window)


def flatten(nested):
    for item in nested:
        if isinstance(item, (list, tuple)):
            yield from flatten(item)
        else:
            yield item


def interleave(*iterables):
    iterators = [iter(it) for it in iterables]
    while iterators:
        alive = []
        for it in iterators:
            try:
                value = next(it)
            except StopIteration:
                continue
            yield value
            alive.append(it)
        iterators = alive


class Countdown:
    def __init__(self, start):
        self._current = start

    def __iter__(self):
        return self

    def __next__(self):
        if self._current <= 0:
            raise StopIteration
        value = self._current
        self._current -= 1
        return value
