"""Урок 5. Включения.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l05_comprehensions
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l05_comprehensions
Каждую функцию можно написать одним-двумя включениями.
"""


def even_squares(xs):
    """Квадраты чётных чисел в порядке следования: [1, 2, 3, 4] -> [4, 16]."""
    raise NotImplementedError


def transpose(matrix):
    """Транспонировать прямоугольную матрицу (список строк): [[1, 2, 3], [4, 5, 6]] -> [[1, 4], [2, 5], [3, 6]].

    Пустая матрица -> []. Подсказка: zip(*matrix) или включение по индексам.
    """
    raise NotImplementedError


def length_map(words):
    """Словарь {слово: длина}; при повторах слов остаётся одна запись.

    length_map(["aa", "b", "aa"]) == {"aa": 2, "b": 1}.
    """
    raise NotImplementedError


def pairs_summing(xs, target):
    """Все пары индексов (i, j), i < j, для которых xs[i] + xs[j] == target.

    Порядок: по возрастанию i, затем j. pairs_summing([1, 2, 3, 4], 5) == [(0, 3), (1, 2)].
    """
    raise NotImplementedError


def primes_up_to(n):
    """Простые числа от 2 до n включительно: primes_up_to(20) == [2, 3, 5, 7, 11, 13, 17, 19].

    n < 2 -> []. Подсказка: all(...) внутри включения.
    """
    raise NotImplementedError


def run_length(s):
    """Кодирование длин серий: "aaabccdd" -> [("a", 3), ("b", 1), ("c", 2), ("d", 2)].

    Пустая строка -> []. Подсказка: itertools.groupby (соседние одинаковые символы).
    """
    raise NotImplementedError
