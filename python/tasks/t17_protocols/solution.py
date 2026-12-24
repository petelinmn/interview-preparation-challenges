"""
РЕШЕНИЕ задачи 17. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: изменяемость, хэшируемость, нужен ли полный
MutableSequence.

Разбор.
  - Итерируемый объект имеет __iter__ и возвращает НОВЫЙ итератор при каждом
    вызове; поэтому два цикла по одному списку независимы. Если вернуть сам
    объект с __next__, цикл «съест» состояние и второй обход пустой.
  - Для срезов __getitem__ получает slice; результат оборачиваем в Playlist:
    срез списка — это копия, значит и здесь копия.
  - Бинарные операторы должны возвращать NotImplemented для чужих типов, а не
    бросать TypeError: Python сам попробует отражённый метод другого операнда и
    выдаст корректную ошибку.
  - __eq__ определён => хэш по умолчанию отключается; явное __hash__ = None
    документирует: объект изменяемый и ключом словаря быть не может.
  - Наследование от collections.abc.MutableSequence требует __getitem__,
    __setitem__, __delitem__, __len__, insert и даёт index, count, append,
    extend, pop, remove, reverse, __iadd__, __contains__, __iter__, __reversed__.
    Здесь реализовано вручную, чтобы показать механику.

Что спрашивают дальше: __slots__, __getattr__, @functools.total_ordering,
порядок разрешения методов (MRO).
"""


class Playlist:
    __hash__ = None

    def __init__(self, tracks=()):
        self._tracks = list(tracks)

    def __len__(self):
        return len(self._tracks)

    def __contains__(self, track):
        return track in self._tracks

    def __getitem__(self, key):
        if isinstance(key, slice):
            return Playlist(self._tracks[key])
        return self._tracks[key]

    def __iter__(self):
        return iter(self._tracks)

    def __reversed__(self):
        return reversed(self._tracks)

    def __add__(self, other):
        if not isinstance(other, Playlist):
            return NotImplemented
        return Playlist(self._tracks + other._tracks)

    def __mul__(self, n):
        if not isinstance(n, int):
            return NotImplemented
        if n < 0:
            raise ValueError("n must be >= 0")
        return Playlist(self._tracks * n)

    def __eq__(self, other):
        if not isinstance(other, Playlist):
            return NotImplemented
        return self._tracks == other._tracks

    def add(self, track):
        self._tracks.append(track)

    def remove(self, track):
        self._tracks.remove(track)

    def move(self, from_index, to_index):
        track = self._tracks.pop(from_index)
        self._tracks.insert(to_index, track)

    def __repr__(self):
        return f"Playlist({self._tracks!r})"

    def __str__(self):
        return ", ".join(self._tracks)
