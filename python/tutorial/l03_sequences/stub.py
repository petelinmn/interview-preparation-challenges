"""Урок 3. Списки, кортежи, срезы.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l03_sequences
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l03_sequences
"""


def chunk(xs, n):
    """Разбить на куски по n элементов (последний может быть короче).

    chunk([1, 2, 3, 4, 5], 2) == [[1, 2], [3, 4], [5]]. n <= 0 -> ValueError.
    Пустой список -> []. Исходный список не менять.
    """
    raise NotImplementedError


def rotate(xs, k):
    """НОВЫЙ список, циклически сдвинутый влево на k позиций (k может быть больше длины
    и отрицательным: сдвиг вправо). rotate([1, 2, 3, 4], 1) == [2, 3, 4, 1].
    Пустой список -> []. Исходный не менять.
    """
    raise NotImplementedError


def dedup_consecutive(xs):
    """Убрать подряд идущие дубликаты, порядок сохраняется: [1, 1, 2, 1] -> [1, 2, 1]."""
    raise NotImplementedError


def moving_sums(xs, w):
    """Суммы по скользящему окну ширины w: ([1, 2, 3, 4], 2) -> [3, 5, 7].

    w <= 0 или w > len(xs) -> [].
    """
    raise NotImplementedError


def insert_sorted(xs, x):
    """Вставить x в ОТСОРТИРОВАННЫЙ список на месте так, чтобы он остался отсортированным.
    Равные элементы: вставлять ПОСЛЕ существующих. Ничего не возвращает.
    Подсказка: bisect.insort_right.
    """
    raise NotImplementedError


def flatten_once(xss):
    """Расплющить один уровень вложенности: [[1, 2], [], [3]] -> [1, 2, 3].

    Элементы вложенных списков не раскрываются: [[[1], 2]] -> [[1], 2].
    """
    raise NotImplementedError


def second_largest(xs):
    """Второе по величине РАЗЛИЧНОЕ значение. Меньше двух различных -> None.

    [5, 5, 3] -> 3; [1] -> None; [2, 2] -> None.
    """
    raise NotImplementedError
