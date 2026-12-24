"""Урок 4. Словари и множества.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l04_dicts
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l04_dicts
"""


def word_count(text):
    """Частота слов: слова разделены любыми пробелами, регистр не важен (приводи к нижнему).

    word_count("Go go GO rust") == {"go": 3, "rust": 1}. Пустой текст -> {}.
    """
    raise NotImplementedError


def group_by_len(words):
    """Сгруппировать слова по длине: {длина: [слова в порядке появления]}.

    group_by_len(["a", "bb", "c"]) == {1: ["a", "c"], 2: ["bb"]}.
    """
    raise NotImplementedError


def unique_in_order(xs):
    """Убрать дубликаты, оставив ПЕРВОЕ вхождение каждого: [3, 1, 3, 2, 1] -> [3, 1, 2].

    Элементы хешируемы. Подсказка: dict.fromkeys или множество `seen`.
    """
    raise NotImplementedError


def invert_multi(d):
    """Инвертировать словарь, значения могут повторяться: {значение: [ключи]}.

    Список ключей отсортирован. invert_multi({"a": 1, "b": 2, "c": 1}) == {1: ["a", "c"], 2: ["b"]}.
    """
    raise NotImplementedError


def merge_sum(a, b):
    """Объединить два словаря чисел; значения одинаковых ключей складываются.

    Исходные словари не менять. merge_sum({"x": 1, "y": 2}, {"y": 10}) == {"x": 1, "y": 12}.
    """
    raise NotImplementedError


def first_repeated(xs):
    """Первый элемент последовательности, который уже встречался раньше, иначе None.

    [2, 5, 1, 5, 2] -> 5. Элементы хешируемы.
    """
    raise NotImplementedError


def deep_get(d, path, default=None):
    """Достать значение из вложенных словарей по пути "a.b.c".

    deep_get({"a": {"b": {"c": 1}}}, "a.b.c") == 1. Если какого-то ключа нет или на
    пути встретилось не-словарь, вернуть default. Пустой путь "" -> сам словарь d.
    """
    raise NotImplementedError
