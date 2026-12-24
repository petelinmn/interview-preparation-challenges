"""
РЕШЕНИЕ задачи 3. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру:
  - Может ли источник быть бесконечным? Тогда никаких list() внутри.
  - Что делать с некорректными строками — пропускать, логировать, падать?

Разбор.
  - Функция с yield не выполняет ни строки тела до первого next(). Поэтому
    проверка size внутри генератора сработает поздно. Паттерн: обычная
    функция валидирует и возвращает внутренний генератор.
  - Генератор одноразовый: после исчерпания он пуст. Список можно обходить
    много раз, генератор — нет.
  - sliding_window держит deque(maxlen=size): старый элемент выпадает сам,
    память O(size).
  - take_while_sum останавливается через return и больше не вызывает next у
    источника — важно для бесконечных или дорогих источников.
  - В read_records ловим именно ValueError от int(), а не голый except, и
    split с maxsplit=1 не нужен: строка с лишними запятыми считается кривой.

Что обычно спрашивают дальше:
  - Что делают send/throw/close и yield from?
  - Как получить то же через itertools (batched в 3.12, pairwise, islice)?
"""
from collections import deque


def chunked(iterable, size):
    if size < 1:
        raise ValueError("size must be >= 1")
    return _chunked(iterable, size)


def _chunked(iterable, size):
    chunk = []
    for item in iterable:
        chunk.append(item)
        if len(chunk) == size:
            yield chunk
            chunk = []
    if chunk:
        yield chunk


def sliding_window(iterable, size):
    if size < 1:
        raise ValueError("size must be >= 1")
    return _sliding_window(iterable, size)


def _sliding_window(iterable, size):
    window = deque(maxlen=size)
    for item in iterable:
        window.append(item)
        if len(window) == size:
            yield tuple(window)


def take_while_sum(numbers, limit):
    total = 0
    for number in numbers:
        if total + number > limit:
            return
        total += number
        yield number


def read_records(lines):
    for line in lines:
        parts = line.strip().split(",")
        if len(parts) != 2:
            continue
        name, age = parts[0].strip(), parts[1].strip()
        try:
            yield name, int(age)
        except ValueError:
            continue
