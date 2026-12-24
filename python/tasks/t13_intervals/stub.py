"""
Задача 13: интервалы

Контекст. Календарь бронирований: надо объединять пересекающиеся промежутки,
искать свободное время и проверять конфликты.

Требования (интервалы — пары (start, end), start < end, полуоткрытые [start, end)):
  1. merge(intervals) -> list: объединяет пересекающиеся и ПЕРЕКРЫВАЮЩИЕСЯ
     интервалы; касающиеся ([1,3) и [3,5)) тоже склеиваются. Результат
     отсортирован. Вход не изменяется. Интервал с start >= end -> ValueError.
  2. free_slots(busy, day_start, day_end) -> list: свободные промежутки внутри
     [day_start, day_end) между занятыми (busy может быть неотсортированным и
     пересекающимся). Пустые промежутки не возвращаются.
  3. has_conflict(intervals) -> bool: есть ли пересечение (касание — НЕ
     конфликт).
  4. max_overlap(intervals) -> int: максимальное число одновременно
     активных интервалов (касание не считается пересечением).

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Полуоткрытые или закрытые границы?
    Время как числа или datetime?)
  - Почему сначала сортировка и какова сложность?
  - Как решить max_overlap «заметающей прямой» (sweep line)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t13

Подсказки:
  1. sorted(intervals) и сравнение start с концом последнего результата.
  2. Для sweep: события (время, +1/-1), при равенстве времени сначала -1.
"""


def merge(intervals):
    raise NotImplementedError


def free_slots(busy, day_start, day_end):
    raise NotImplementedError


def has_conflict(intervals):
    raise NotImplementedError


def max_overlap(intervals):
    raise NotImplementedError
