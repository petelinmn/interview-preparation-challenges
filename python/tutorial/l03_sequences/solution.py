"""Решение урока 3.

Разбор:
  * chunk: срезы с шагом n; range(0, len, n) выдаёт начала кусков. Для n <= 0 range
    выбросил бы свою ошибку (шаг 0) или молча ничего не сделал бы, поэтому проверяем явно.
  * rotate: k % len нормализует любой сдвиг (в Python % для положительного модуля
    всегда неотрицателен), затем склейка двух срезов создаёт новый список.
  * dedup_consecutive: сравниваем с последним добавленным элементом.
  * moving_sums: срез на каждой позиции; для больших окон лучше скользящая сумма
    (прибавили новый, вычли ушедший), здесь важна читаемость.
  * insert_sorted: insort_right вставляет справа от равных, O(log n) поиск + O(n) сдвиг.
  * flatten_once: itertools.chain.from_iterable или вложенное включение.
  * second_largest: set убирает повторы, sorted даёт порядок.
"""
import bisect
from itertools import chain


def chunk(xs, n):
    if n <= 0:
        raise ValueError("n must be positive")
    return [list(xs[i : i + n]) for i in range(0, len(xs), n)]


def rotate(xs, k):
    if not xs:
        return []
    k %= len(xs)
    return list(xs[k:]) + list(xs[:k])


def dedup_consecutive(xs):
    out = []
    for x in xs:
        if not out or out[-1] != x:
            out.append(x)
    return out


def moving_sums(xs, w):
    if w <= 0 or w > len(xs):
        return []
    return [sum(xs[i : i + w]) for i in range(len(xs) - w + 1)]


def insert_sorted(xs, x):
    bisect.insort_right(xs, x)


def flatten_once(xss):
    return list(chain.from_iterable(xss))


def second_largest(xs):
    distinct = sorted(set(xs), reverse=True)
    return distinct[1] if len(distinct) >= 2 else None
