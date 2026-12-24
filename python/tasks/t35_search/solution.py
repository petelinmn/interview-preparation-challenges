"""
РЕШЕНИЕ задачи 35. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: дубликаты, точность для вещественных, монотонность условия.

Разбор.
  - Универсальный шаблон: первое n в [lo, hi), для которого pred(n) верно.
    Инвариант: ответ в [lo, hi]; pred(i) ложно для всех i < lo, истинно для i >= hi.
    Цикл while lo < hi: mid = lo + (hi - lo) // 2; если pred(mid) — hi = mid, иначе
    lo = mid + 1. Полуинтервал исключает off-by-one и бесконечные циклы.
  - lower_bound = first_true(0, len, lambda i: a[i] >= x); upper_bound — с «>».
  - «Бинарный поиск по ответу»: когда ответ — число, а проверить «подходит ли
    значение» легко и условие монотонно (isqrt, грузоподъёмность), ищем границу.
  - В Python целые не переполняются, но формула lo + (hi-lo)//2 — привычка
    для C/Java/Go.
  - Сдвинутый массив: на каждом шаге одна из половин отсортирована; смотрим,
    лежит ли x в отсортированной половине.

Что спрашивают дальше: поиск на вещественных (фиксированное число итераций),
тернарный поиск, поиск пика, k-й элемент двух отсортированных массивов.
"""


def first_true(lo, hi, pred):
    while lo < hi:
        mid = lo + (hi - lo) // 2
        if pred(mid):
            hi = mid
        else:
            lo = mid + 1
    return lo


def lower_bound(a, x):
    return first_true(0, len(a), lambda i: a[i] >= x)


def upper_bound(a, x):
    return first_true(0, len(a), lambda i: a[i] > x)


def count_in_range(a, lo, hi):
    if lo > hi:
        return 0
    return upper_bound(a, hi) - lower_bound(a, lo)


def search(a, x):
    i = lower_bound(a, x)
    return i if i < len(a) and a[i] == x else -1


def isqrt_floor(n):
    if n < 0:
        raise ValueError("n must be >= 0")
    return first_true(0, n + 2, lambda r: r * r > n) - 1


def min_capacity(weights, days):
    if not weights:
        return 0

    def fits(capacity):
        used, load = 1, 0
        for w in weights:
            if load + w > capacity:
                used += 1
                load = 0
            load += w
        return used <= days

    return first_true(max(weights), sum(weights) + 1, fits)


def find_in_rotated(a, x):
    lo, hi = 0, len(a) - 1
    while lo <= hi:
        mid = (lo + hi) // 2
        if a[mid] == x:
            return mid
        if a[lo] <= a[mid]:
            if a[lo] <= x < a[mid]:
                hi = mid - 1
            else:
                lo = mid + 1
        else:
            if a[mid] < x <= a[hi]:
                lo = mid + 1
            else:
                hi = mid - 1
    return -1
