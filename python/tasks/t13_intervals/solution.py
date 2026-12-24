"""
РЕШЕНИЕ задачи 13. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: открытые/закрытые границы, тип времени, большие объёмы.

Разбор.
  - Сортировка по началу — ключ ко всему: после неё достаточно сравнивать
    начало очередного интервала с концом последнего объединённого. O(n log n).
  - Полуоткрытые интервалы [a, b) убирают двусмысленность на границах: касание
    не конфликт, но merge склеивает такие интервалы в один.
  - free_slots = merge(busy), затем промежутки между ними, обрезанные по дню.
  - max_overlap: события (t, +1) и (t, -1); при равных t закрытие идёт раньше
    открытия, иначе касание посчиталось бы пересечением. Кортеж (t, -1) < (t, +1)
    при обычной сортировке — это и даёт нужный порядок.
  - has_conflict — это max_overlap > 1, но можно проще: после сортировки
    сравнить соседей.

Что спрашивают дальше: interval tree, вставка интервала в отсортированный
список (bisect), задача про переговорные комнаты (heap).
"""


def _check(intervals):
    for start, end in intervals:
        if start >= end:
            raise ValueError(f"bad interval: {(start, end)}")


def merge(intervals):
    _check(intervals)
    result = []
    for start, end in sorted(intervals):
        if result and start <= result[-1][1]:
            result[-1] = (result[-1][0], max(result[-1][1], end))
        else:
            result.append((start, end))
    return result


def free_slots(busy, day_start, day_end):
    slots = []
    cursor = day_start
    for start, end in merge(busy):
        if start > cursor:
            slots.append((cursor, min(start, day_end)))
        cursor = max(cursor, end)
        if cursor >= day_end:
            return [s for s in slots if s[0] < s[1]]
    if cursor < day_end:
        slots.append((cursor, day_end))
    return [s for s in slots if s[0] < s[1]]


def max_overlap(intervals):
    _check(intervals)
    events = []
    for start, end in intervals:
        events.append((start, 1))
        events.append((end, -1))
    best = current = 0
    for _, delta in sorted(events):
        current += delta
        best = max(best, current)
    return best


def has_conflict(intervals):
    return max_overlap(intervals) > 1
