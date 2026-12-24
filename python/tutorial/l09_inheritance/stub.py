"""Урок 9. Наследование и протоколы.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l09_inheritance
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l09_inheritance
"""
import math
from abc import ABC, abstractmethod
from collections import UserDict


class Shape(ABC):
    """Готовый абстрактный базовый класс."""

    @abstractmethod
    def area(self):
        """Площадь."""

    @abstractmethod
    def perimeter(self):
        """Периметр."""

    def describe(self):
        return f"{type(self).__name__}: area={self.area():.2f}, perimeter={self.perimeter():.2f}"


class Circle(Shape):
    """Круг радиуса r (атрибут r). Отрицательный радиус -> ValueError.
    area = pi * r^2, perimeter = 2 * pi * r (math.pi).
    """

    def __init__(self, r):
        raise NotImplementedError

    def area(self):
        raise NotImplementedError

    def perimeter(self):
        raise NotImplementedError


class Rectangle(Shape):
    """Прямоугольник w x h (атрибуты w, h). Отрицательные стороны -> ValueError."""

    def __init__(self, w, h):
        raise NotImplementedError

    def area(self):
        raise NotImplementedError

    def perimeter(self):
        raise NotImplementedError


class Square(Rectangle):
    """Квадрат: подкласс Rectangle, конструктор принимает ОДНУ сторону (через super().__init__).
    Площадь и периметр наследуются.
    """

    def __init__(self, side):
        raise NotImplementedError


class Animal:
    """Готовый базовый класс: speak() использует name и sound()."""

    def __init__(self, name):
        self.name = name

    def sound(self):
        raise NotImplementedError

    def speak(self):
        return f"{self.name} says {self.sound()}"


class Dog(Animal):
    """Звук "woof"; конструктор Dog(name) — наследуется."""

    def sound(self):
        raise NotImplementedError


class Cat(Animal):
    """Звук "meow"."""

    def sound(self):
        raise NotImplementedError


class Cow(Animal):
    """Безымянная корова: Cow() без аргументов, name всегда "Cow" (через super().__init__), звук "moo"."""

    def __init__(self):
        raise NotImplementedError

    def sound(self):
        raise NotImplementedError


def chorus(speakers):
    """speak() каждого объекта через "; ". Утиная типизация: подходит ЛЮБОЙ объект с методом speak().
    Пустой набор -> "".
    """
    raise NotImplementedError


def render_all(items):
    """Вызвать draw() у каждого объекта и склеить результаты через перевод строки.
    Объекты не связаны наследованием, у каждого просто есть метод draw() (протокол Drawable).
    Пустой набор -> "".
    """
    raise NotImplementedError


class JsonMixin:
    """Миксин: to_json() сериализует публичные атрибуты экземпляра в JSON-строку.

    Ключи отсортированы, атрибуты, имена которых начинаются с "_", пропускаются.
    Подсказка: vars(self), json.dumps(..., sort_keys=True).
    """

    def to_json(self):
        raise NotImplementedError


class User(JsonMixin):
    """Готовый класс, использующий миксин."""

    def __init__(self, name, age):
        self.name = name
        self.age = age
        self._token = "secret"


class CaseInsensitiveDict(UserDict):
    """Словарь, ключи-строки которого не различают регистр; хранит ключи в нижнем регистре.

    d["Key"] = 1; d["KEY"] == 1; "key" in d; del d["KEY"]; d.get("kEy"); update(...) и
    конструктор CaseInsensitiveDict({"A": 1}) тоже нормализуют ключи.
    Подсказка: переопределяй __setitem__, __getitem__, __delitem__, __contains__ у UserDict.
    """

    def __setitem__(self, key, value):
        raise NotImplementedError

    def __getitem__(self, key):
        raise NotImplementedError

    def __delitem__(self, key):
        raise NotImplementedError

    def __contains__(self, key):
        raise NotImplementedError
