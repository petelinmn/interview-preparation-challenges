"""Решение урока 5.

Разбор:
  * even_squares: фильтр + преобразование в одном включении.
  * transpose: zip(*matrix) «разворачивает» строки в столбцы, включение превращает кортежи в списки.
  * length_map: словарное включение; повторные ключи перезаписываются тем же значением.
  * pairs_summing: два вложенных for; второй начинается с i + 1, поэтому i < j.
  * primes_up_to: all(...) по делителям до корня; для больших n лучше решето Эратосфена.
  * run_length: groupby группирует СОСЕДНИЕ равные элементы, длина серии = sum(1 for _ in group).
"""
from itertools import groupby


def even_squares(xs):
    return [x * x for x in xs if x % 2 == 0]


def transpose(matrix):
    return [list(col) for col in zip(*matrix)]


def length_map(words):
    return {w: len(w) for w in words}


def pairs_summing(xs, target):
    return [(i, j) for i in range(len(xs)) for j in range(i + 1, len(xs)) if xs[i] + xs[j] == target]


def primes_up_to(n):
    return [p for p in range(2, n + 1) if all(p % d for d in range(2, int(p**0.5) + 1))]


def run_length(s):
    return [(ch, sum(1 for _ in group)) for ch, group in groupby(s)]
