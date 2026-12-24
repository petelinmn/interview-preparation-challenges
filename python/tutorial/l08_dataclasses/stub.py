"""Урок 8. dataclass, Enum, NamedTuple.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l08_dataclasses
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l08_dataclasses

Здесь классы заданы «голыми»: добавь декораторы, базовые классы и поля.
"""


class Money:
    """Деньги в копейках: НЕИЗМЕНЯЕМЫЙ dataclass (frozen=True) с упорядочиванием (order=True).

    Поля по порядку: amount_cents: int, currency: str = "USD".
    * add(other) -> новый Money; разные валюты -> ValueError;
    * __str__: "12.34 USD", для отрицательных "-0.05 USD" (знак впереди, копейки двумя цифрами).
    Сравнение (<) идёт по полям: сначала сумма, потом валюта.
    """

    def add(self, other):
        raise NotImplementedError

    def __str__(self):
        raise NotImplementedError


class Task:
    """Задача: изменяемый dataclass с полями id: int, title: str,
    tags: list[str] (новый пустой список для каждой задачи), done: bool = False.

    __post_init__: title обрезается по краям (strip); после обрезки пустой -> ValueError.
    """


class Color:
    """Перечисление Enum: RED = "r", GREEN = "g", BLUE = "b".

    classmethod parse(text): принимает имя ("red", "RED") или значение ("r") без учёта
    регистра и возвращает член перечисления; иначе ValueError.
    """

    @classmethod
    def parse(cls, text):
        raise NotImplementedError


class Priority:
    """IntEnum: LOW = 1, MEDIUM = 2, HIGH = 3 (члены сравниваются как числа)."""


def most_urgent(priorities):
    """Наивысший приоритет из последовательности Priority; пустая -> None."""
    raise NotImplementedError


class Version:
    """NamedTuple: major: int, minor: int, patch: int = 0.

    * classmethod parse("1.2.3") -> Version(1, 2, 3); "1.2" -> Version(1, 2, 0);
      нечисловые части, лишние/недостающие части -> ValueError;
    * __str__ -> "1.2.3".
    Версии сравниваются как кортежи: Version(1, 2, 3) < Version(1, 10, 0).
    """

    @classmethod
    def parse(cls, text):
        raise NotImplementedError

    def __str__(self):
        raise NotImplementedError
