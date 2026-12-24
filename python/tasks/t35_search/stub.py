"""
Задача 35: бинарный поиск и его вариации

Контекст. Бинарный поиск — основа множества задач: «найти границу», «найти
минимальное значение, для которого условие верно».

Требования (отсортированные по возрастанию списки; без использования
bisect — реализуй сам, а в тестах результат сверяется с bisect):
  1. lower_bound(a, x) -> индекс первого элемента >= x (len(a), если такого
     нет); upper_bound(a, x) -> индекс первого элемента > x.
  2. count_in_range(a, lo, hi) -> число элементов lo <= v <= hi за O(log n).
  3. search(a, x) -> индекс ЛЮБОГО вхождения x или -1.
  4. first_true(lo, hi, pred) -> наименьшее целое n из [lo, hi), для которого
     pred(n) истинно, при условии монотонности (сначала False, потом True);
     hi, если истинного нет. Вызовов pred — O(log(hi - lo)).
  5. isqrt_floor(n) -> floor(sqrt(n)) для целых n >= 0 без math.sqrt и без
     переполнения на огромных числах (используй first_true); n < 0 -> ValueError.
  6. min_capacity(weights, days) -> наименьшая грузоподъёмность корабля,
     позволяющая отправить все посылки в заданном порядке за `days` дней
     (классическая задача «ship packages»): каждый день грузим подряд идущие
     посылки, пока не превысим вместимость. days >= 1, все веса > 0,
     пустой список -> 0.
  7. find_in_rotated(a, x) -> индекс x в циклически сдвинутом отсортированном
     списке БЕЗ повторов или -1, за O(log n).

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Дубликаты? Вещественные числа и
    точность? Условие монотонно — докажи.)
  - Почему mid = lo + (hi - lo) // 2 (в других языках — переполнение)?
  - Как выбрать инвариант цикла: полуинтервал [lo, hi) без «бесконечных»
    циклов и off-by-one?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t35

Подсказки:
  1. Все функции — частные случаи first_true.
  2. min_capacity: диапазон [max(weights), sum(weights)], pred — «хватает ли days».
"""


def lower_bound(a, x):
    raise NotImplementedError


def upper_bound(a, x):
    raise NotImplementedError


def count_in_range(a, lo, hi):
    raise NotImplementedError


def search(a, x):
    raise NotImplementedError


def first_true(lo, hi, pred):
    raise NotImplementedError


def isqrt_floor(n):
    raise NotImplementedError


def min_capacity(weights, days):
    raise NotImplementedError


def find_in_rotated(a, x):
    raise NotImplementedError
