"""Решение урока 14.

Разбор:
  * top_n_words: Counter + явная сортировка по (-частота, слово): most_common при равных
    частотах отдаёт порядок первого появления.
  * group_anagrams: словарь сохраняет порядок вставки, так что группы выходят в порядке
    первого появления; ключ — отсортированные буквы в нижнем регистре.
  * merge_sorted: heapq.merge ленив и работает за O(n log m) для m списков.
  * k_smallest: nsmallest(k, xs) использует кучу размера k.
  * sliding_max: в deque храним индексы, значения по которым убывают; слева самый большой.
    Индексы за пределами окна удаляем слева, меньшие нового элемента — справа. Каждый индекс
    входит и выходит один раз: O(n).
  * LRUCache: OrderedDict держит порядок использования; get и put делают move_to_end;
    при переполнении popitem(last=False) убирает самый старый. __contains__ не трогает порядок.
"""
import heapq
import re
from collections import Counter, OrderedDict, defaultdict, deque


def top_n_words(text, n):
    if n <= 0:
        return []
    words = re.findall(r"[^\W_]+", text.lower())
    counts = Counter(words)
    ordered = sorted(counts.items(), key=lambda kv: (-kv[1], kv[0]))
    return ordered[:n]


def group_anagrams(words):
    groups = defaultdict(list)
    for w in words:
        groups["".join(sorted(w.lower()))].append(w)
    return list(groups.values())


def merge_sorted(*lists):
    return list(heapq.merge(*lists))


def k_smallest(xs, k):
    if k <= 0:
        return []
    return heapq.nsmallest(k, xs)


def sliding_max(xs, k):
    if k <= 0 or k > len(xs):
        return []
    window = deque()  # индексы; значения xs[i] по убыванию
    result = []
    for i, x in enumerate(xs):
        while window and window[0] <= i - k:
            window.popleft()
        while window and xs[window[-1]] <= x:
            window.pop()
        window.append(i)
        if i >= k - 1:
            result.append(xs[window[0]])
    return result


class LRUCache:
    def __init__(self, capacity):
        if capacity < 1:
            raise ValueError("capacity must be >= 1")
        self._capacity = capacity
        self._data = OrderedDict()

    def get(self, key, default=None):
        if key not in self._data:
            return default
        self._data.move_to_end(key)
        return self._data[key]

    def put(self, key, value):
        self._data[key] = value
        self._data.move_to_end(key)
        if len(self._data) > self._capacity:
            self._data.popitem(last=False)

    def __len__(self):
        return len(self._data)

    def __contains__(self, key):
        return key in self._data

    def keys(self):
        return list(self._data)
