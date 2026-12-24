"""Урок 14. Стандартная библиотека.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l14_stdlib
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l14_stdlib
"""


def top_n_words(text, n):
    """n самых частых слов текста как список пар (слово, частота).

    Слово — последовательность букв и цифр (str.isalnum), без учёта регистра (в нижнем регистре).
    Порядок: частота по убыванию, при равенстве — слово по возрастанию (Counter.most_common сам по
    алфавиту НЕ сортирует). n <= 0 или нет слов -> [].
    Подсказка: re.findall(r"[^\\W_]+", text.lower()) — но без одиночных \\w в докстринге.
    """
    raise NotImplementedError


def group_anagrams(words):
    """Сгруппировать анаграммы (регистр не важен): список групп, внутри группы порядок появления,
    группы идут в порядке первого появления. Исходный регистр слов сохраняется.

    group_anagrams(["listen", "Silent", "cat", "enlist"]) == [["listen", "Silent", "enlist"], ["cat"]].
    Подсказка: defaultdict(list), ключ "".join(sorted(word.lower())).
    """
    raise NotImplementedError


def merge_sorted(*lists):
    """Слить любое число отсортированных списков в один отсортированный список. Подсказка: heapq.merge."""
    raise NotImplementedError


def k_smallest(xs, k):
    """k наименьших элементов по возрастанию (с повторами). k <= 0 -> []; k больше длины — все.
    Подсказка: heapq.nsmallest — быстрее полной сортировки при малом k.
    """
    raise NotImplementedError


def sliding_max(xs, k):
    """Максимум в каждом окне ширины k: sliding_max([1, 3, -1, -3, 5, 3, 6, 7], 3) == [3, 3, 5, 5, 6, 7].

    k <= 0 или k > len(xs) -> []. Сложность O(n): монотонная очередь индексов (deque).
    """
    raise NotImplementedError


class LRUCache:
    """Кэш с вытеснением давно не использованных элементов (least recently used).

    * LRUCache(capacity): capacity < 1 -> ValueError;
    * get(key, default=None): возвращает значение и помечает ключ как «недавно использованный»;
    * put(key, value): добавляет/обновляет и помечает; если элементов больше capacity —
      удаляется самый давно неиспользованный;
    * len(cache), `key in cache` (проверка НЕ меняет порядок использования), keys() — ключи от
      самого старого к самому новому.
    Подсказка: collections.OrderedDict, move_to_end, popitem(last=False).
    """

    def __init__(self, capacity):
        raise NotImplementedError

    def get(self, key, default=None):
        raise NotImplementedError

    def put(self, key, value):
        raise NotImplementedError

    def __len__(self):
        raise NotImplementedError

    def __contains__(self, key):
        raise NotImplementedError

    def keys(self):
        raise NotImplementedError
