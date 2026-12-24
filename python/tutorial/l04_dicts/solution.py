"""Решение урока 4.

Разбор:
  * word_count: Counter(...) — это dict; приводим к обычному dict для чистого результата.
  * group_by_len: setdefault создаёт список при первом обращении к ключу.
  * unique_in_order: dict.fromkeys сохраняет порядок вставки и убирает повторы.
  * invert_multi: сортируем ключи заранее, тогда списки получаются отсортированными.
  * merge_sum: копия первого словаря + прибавление второго, исходные не меняются.
  * first_repeated: множество увиденных, проверка O(1).
  * deep_get: идём вниз по частям пути; на не-словаре останавливаемся.
"""
from collections import Counter


def word_count(text):
    return dict(Counter(text.lower().split()))


def group_by_len(words):
    groups = {}
    for w in words:
        groups.setdefault(len(w), []).append(w)
    return groups


def unique_in_order(xs):
    return list(dict.fromkeys(xs))


def invert_multi(d):
    result = {}
    for k in sorted(d):
        result.setdefault(d[k], []).append(k)
    return result


def merge_sum(a, b):
    result = dict(a)
    for k, v in b.items():
        result[k] = result.get(k, 0) + v
    return result


def first_repeated(xs):
    seen = set()
    for x in xs:
        if x in seen:
            return x
        seen.add(x)
    return None


def deep_get(d, path, default=None):
    if path == "":
        return d
    current = d
    for key in path.split("."):
        if not isinstance(current, dict) or key not in current:
            return default
        current = current[key]
    return current
