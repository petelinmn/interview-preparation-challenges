"""Решение урока 7.

Разбор:
  * Rect: __eq__ возвращает NotImplemented для чужого типа (Python сам попробует отражённый
    вызов и в итоге вернёт False). Определив __eq__, мы потеряли __hash__ — это нормально для
    изменяемого объекта (scale меняет размеры, значит, хеш не должен быть стабильным).
  * Ticker / Account.balance: значение в «внутреннем» атрибуте _value, наружу — свойство без сеттера.
    Account проверяет все условия ДО изменения, поэтому при ошибке состояние не меняется.
  * Vec2: неизменяемая «математика»; __rmul__ даёт `2 * v`. NotImplemented вместо исключения
    позволяет Python выбрать другой способ или бросить TypeError.
  * Temperature: единственный источник истины — _celsius; остальные свойства вычисляются.
    Сеттер fahrenheit пользуется сеттером celsius, чтобы не дублировать проверку.
"""
import math


class InsufficientFunds(Exception):
    def __init__(self, needed, available):
        super().__init__(f"need {needed}, available {available}")
        self.needed = needed
        self.available = available


class Rect:
    def __init__(self, w, h):
        self.w = w
        self.h = h

    @classmethod
    def square(cls, side):
        return cls(side, side)

    def area(self):
        return self.w * self.h

    def perimeter(self):
        return 2 * (self.w + self.h)

    def is_square(self):
        return self.w == self.h

    def scale(self, k):
        self.w *= k
        self.h *= k

    def fits_into(self, other):
        return self.w <= other.w and self.h <= other.h

    def __repr__(self):
        return f"Rect({self.w!r}, {self.h!r})"

    def __eq__(self, other):
        if not isinstance(other, Rect):
            return NotImplemented
        return (self.w, self.h) == (other.w, other.h)


class Ticker:
    def __init__(self):
        self._value = 0

    @property
    def value(self):
        return self._value

    def incr(self):
        self._value += 1
        return self._value

    def reset(self):
        self._value = 0


class Account:
    def __init__(self, owner, balance=0):
        if balance < 0:
            raise ValueError("balance must be >= 0")
        self.owner = owner
        self._balance = balance

    @property
    def balance(self):
        return self._balance

    def deposit(self, amount):
        if amount <= 0:
            raise ValueError("amount must be positive")
        self._balance += amount

    def withdraw(self, amount):
        if amount <= 0:
            raise ValueError("amount must be positive")
        if amount > self._balance:
            raise InsufficientFunds(amount, self._balance)
        self._balance -= amount


class Vec2:
    def __init__(self, x, y):
        self.x = x
        self.y = y

    def __repr__(self):
        return f"Vec2({self.x!r}, {self.y!r})"

    def __eq__(self, other):
        if not isinstance(other, Vec2):
            return NotImplemented
        return (self.x, self.y) == (other.x, other.y)

    def __hash__(self):
        return hash((self.x, self.y))

    def __add__(self, other):
        if not isinstance(other, Vec2):
            return NotImplemented
        return Vec2(self.x + other.x, self.y + other.y)

    def __sub__(self, other):
        if not isinstance(other, Vec2):
            return NotImplemented
        return Vec2(self.x - other.x, self.y - other.y)

    def __mul__(self, k):
        if isinstance(k, bool) or not isinstance(k, (int, float)):
            return NotImplemented
        return Vec2(self.x * k, self.y * k)

    __rmul__ = __mul__

    def __neg__(self):
        return Vec2(-self.x, -self.y)

    def __abs__(self):
        return math.hypot(self.x, self.y)

    def __bool__(self):
        return bool(self.x or self.y)

    def __iter__(self):
        yield self.x
        yield self.y


class Temperature:
    def __init__(self, celsius):
        self.celsius = celsius  # через сеттер: проверка в одном месте

    @property
    def celsius(self):
        return self._celsius

    @celsius.setter
    def celsius(self, value):
        if value < -273.15:
            raise ValueError("below absolute zero")
        self._celsius = value

    @property
    def fahrenheit(self):
        return self._celsius * 9 / 5 + 32

    @fahrenheit.setter
    def fahrenheit(self, value):
        self.celsius = (value - 32) * 5 / 9

    @property
    def kelvin(self):
        return self._celsius + 273.15

    @classmethod
    def from_fahrenheit(cls, f):
        t = cls(0)
        t.fahrenheit = f
        return t
