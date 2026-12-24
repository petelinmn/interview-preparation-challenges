"""Решение урока 8.

Разбор:
  * Money: frozen=True + order=True дают неизменяемость, хеш и сравнения «бесплатно».
    Форматирование копеек через divmod от модуля суммы: знак обрабатываем отдельно, иначе
    divmod(-5, 100) == (-1, 95).
  * Task: default_factory=list, чтобы у каждой задачи был свой список; strip в __post_init__
    (присваивание полю разрешено, потому что класс не frozen).
  * Color.parse: сначала по значению, потом по имени, всё в нижнем регистре.
  * Priority(IntEnum): max() работает сразу, потому что члены — настоящие числа.
  * Version(NamedTuple): parse через split(".") и int(); метод str собирается из полей.
"""
from dataclasses import dataclass, field
from enum import Enum, IntEnum
from typing import NamedTuple


@dataclass(frozen=True, order=True)
class Money:
    amount_cents: int
    currency: str = "USD"

    def add(self, other):
        if self.currency != other.currency:
            raise ValueError("currency mismatch")
        return Money(self.amount_cents + other.amount_cents, self.currency)

    def __str__(self):
        sign = "-" if self.amount_cents < 0 else ""
        major, minor = divmod(abs(self.amount_cents), 100)
        return f"{sign}{major}.{minor:02d} {self.currency}"


@dataclass
class Task:
    id: int
    title: str
    tags: list[str] = field(default_factory=list)
    done: bool = False

    def __post_init__(self):
        self.title = self.title.strip()
        if not self.title:
            raise ValueError("title must not be empty")


class Color(Enum):
    RED = "r"
    GREEN = "g"
    BLUE = "b"

    @classmethod
    def parse(cls, text):
        key = text.strip().lower()
        for member in cls:
            if key in (member.value, member.name.lower()):
                return member
        raise ValueError(f"unknown color: {text!r}")


class Priority(IntEnum):
    LOW = 1
    MEDIUM = 2
    HIGH = 3


def most_urgent(priorities):
    return max(priorities, default=None)


class Version(NamedTuple):
    major: int
    minor: int
    patch: int = 0

    @classmethod
    def parse(cls, text):
        parts = text.split(".")
        if not 2 <= len(parts) <= 3:
            raise ValueError(f"bad version: {text!r}")
        return cls(*(int(p) for p in parts))  # int() сам бросит ValueError на мусоре

    def __str__(self):
        return f"{self.major}.{self.minor}.{self.patch}"
