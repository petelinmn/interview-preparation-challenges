"""Решение урока 6.

Разбор:
  * make_adder: замыкание захватывает n; никакого состояния менять не нужно.
  * make_counter: счётчик живёт в замыкании; nonlocal позволяет присваивать внешней переменной.
  * compose: functools.reduce по списку функций, начальное значение — аргумент.
  * total: *nums собирает позиционные аргументы в кортеж; start — параметр только по имени
    (идёт после *nums).
  * build_url: strip("/") у каждого сегмента; kwargs сохраняют порядок передачи.
  * append_to: None как сторожевое значение вместо изменяемого значения по умолчанию.
"""
from functools import reduce


def make_adder(n):
    return lambda x: x + n


def make_counter():
    count = 0

    def inc():
        nonlocal count
        count += 1
        return count

    return inc


def compose(*fns):
    def composed(x):
        return reduce(lambda acc, f: f(acc), fns, x)

    return composed


def total(*nums, start=0):
    return start + sum(nums)


def build_url(base, *path, **params):
    parts = [base.rstrip("/")] + [p.strip("/") for p in path]
    url = "/".join(parts)
    if params:
        url += "?" + "&".join(f"{k}={v}" for k, v in params.items())
    return url


def append_to(item, target=None):
    if target is None:
        target = []
    target.append(item)
    return target


def apply_n(f, n, x):
    for _ in range(n):
        x = f(x)
    return x
