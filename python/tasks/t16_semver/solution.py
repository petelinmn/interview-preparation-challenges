"""
РЕШЕНИЕ задачи 16. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: полный semver или упрощённый, build-метаданные,
диапазоны как в npm/pip.

Разбор.
  - Строки сравнивать нельзя: "1.10.0" < "1.9.0" лексикографически. Нужны числа.
  - Ключ сравнения собираем так, чтобы обычное сравнение кортежей давало
    правила semver: у релиза флаг 1, у prerelease 0, поэтому prerelease меньше.
    Идентификаторы prerelease кодируем как (0, число) или (1, строка): числовой
    меньше строкового; более короткий список меньше при равном префиксе — это
    поведение сравнения кортежей/списков в Python по умолчанию.
  - __eq__ и __hash__ строятся из одного ключа — иначе нарушится контракт
    (равные объекты обязаны иметь равные хэши).
  - total_ordering достраивает <=, >, >= по __eq__ и __lt__.
  - ^ и ~ — это раскрытие в пару границ [нижняя, верхняя); верхняя для ^0.x
    сдвигается по minor, как в npm.
  - Парсинг регуляркой с fullmatch: ведущие нули и пустые идентификаторы
    отсекаются в шаблоне.

Что спрашивают дальше: разрешение зависимостей (SAT), packaging.version из
стандартной библиотеки экосистемы, диапазоны «1.x».
"""
import re
from functools import total_ordering

_NUM = r"(0|[1-9]\d*)"
_ID = r"[0-9A-Za-z-]+"
_VERSION = re.compile(rf"{_NUM}\.{_NUM}\.{_NUM}(?:-({_ID}(?:\.{_ID})*))?")
_CONSTRAINT = re.compile(r"(>=|<=|==|<|>|\^|~)(.+)")


@total_ordering
class Version:
    __slots__ = ("major", "minor", "patch", "pre")

    def __init__(self, major, minor, patch, pre=()):
        object.__setattr__(self, "major", major)
        object.__setattr__(self, "minor", minor)
        object.__setattr__(self, "patch", patch)
        object.__setattr__(self, "pre", tuple(pre))

    def __setattr__(self, name, value):
        raise AttributeError("Version is immutable")

    @classmethod
    def parse(cls, text):
        match = _VERSION.fullmatch(text)
        if match is None:
            raise ValueError(f"invalid version: {text!r}")
        major, minor, patch, pre = match.groups()
        return cls(int(major), int(minor), int(patch), pre.split(".") if pre else ())

    def _key(self):
        pre_key = [(0, int(i), "") if i.isdigit() else (1, 0, i) for i in self.pre]
        return (self.major, self.minor, self.patch, 0 if self.pre else 1, pre_key)

    def __eq__(self, other):
        return isinstance(other, Version) and self._key() == other._key()

    def __lt__(self, other):
        if not isinstance(other, Version):
            return NotImplemented
        return self._key() < other._key()

    def __hash__(self):
        return hash((self.major, self.minor, self.patch, self.pre))

    def __str__(self):
        base = f"{self.major}.{self.minor}.{self.patch}"
        return base + ("-" + ".".join(self.pre) if self.pre else "")

    def __repr__(self):
        return f"Version({str(self)!r})"


def _one(version, constraint):
    match = _CONSTRAINT.fullmatch(constraint.strip())
    if match is None:
        raise ValueError(f"invalid constraint: {constraint!r}")
    op, text = match.groups()
    target = Version.parse(text.strip())
    if op == ">=":
        return version >= target
    if op == "<=":
        return version <= target
    if op == "==":
        return version == target
    if op == "<":
        return version < target
    if op == ">":
        return version > target
    if op == "~":
        return target <= version < Version(target.major, target.minor + 1, 0)
    if target.major > 0:
        upper = Version(target.major + 1, 0, 0)
    else:
        upper = Version(0, target.minor + 1, 0)
    return target <= version < upper


def satisfies(version, constraint):
    return all(_one(version, part) for part in constraint.split(","))


def latest(versions, constraint=None, include_prerelease=False):
    candidates = [
        v for v in versions
        if (include_prerelease or not v.pre) and (constraint is None or satisfies(v, constraint))
    ]
    return max(candidates, default=None)
