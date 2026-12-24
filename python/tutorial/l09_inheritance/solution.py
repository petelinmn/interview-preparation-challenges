"""Решение урока 9.

Разбор:
  * Square(Rectangle): конструктор принимает одну сторону и передаёт её дважды в super().__init__;
    площадь и периметр наследуются без переопределения.
  * Dog/Cat/Cow: переопределяем только sound(); speak() берётся из Animal. Cow задаёт имя сама.
  * chorus / render_all: никаких isinstance — просто вызываем метод (утиная типизация).
  * JsonMixin: vars(self) возвращает __dict__; фильтруем по префиксу "_".
  * CaseInsensitiveDict: UserDict хранит данные в self.data и вызывает наши __setitem__ из update()
    и из конструктора, поэтому достаточно нормализовать ключ в четырёх методах.
"""
import json
import math
from abc import ABC, abstractmethod
from collections import UserDict


class Shape(ABC):
    @abstractmethod
    def area(self):
        """Площадь."""

    @abstractmethod
    def perimeter(self):
        """Периметр."""

    def describe(self):
        return f"{type(self).__name__}: area={self.area():.2f}, perimeter={self.perimeter():.2f}"


class Circle(Shape):
    def __init__(self, r):
        if r < 0:
            raise ValueError("radius must be >= 0")
        self.r = r

    def area(self):
        return math.pi * self.r**2

    def perimeter(self):
        return 2 * math.pi * self.r


class Rectangle(Shape):
    def __init__(self, w, h):
        if w < 0 or h < 0:
            raise ValueError("sides must be >= 0")
        self.w = w
        self.h = h

    def area(self):
        return self.w * self.h

    def perimeter(self):
        return 2 * (self.w + self.h)


class Square(Rectangle):
    def __init__(self, side):
        super().__init__(side, side)


class Animal:
    def __init__(self, name):
        self.name = name

    def sound(self):
        raise NotImplementedError

    def speak(self):
        return f"{self.name} says {self.sound()}"


class Dog(Animal):
    def sound(self):
        return "woof"


class Cat(Animal):
    def sound(self):
        return "meow"


class Cow(Animal):
    def __init__(self):
        super().__init__("Cow")

    def sound(self):
        return "moo"


def chorus(speakers):
    return "; ".join(s.speak() for s in speakers)


def render_all(items):
    return "\n".join(item.draw() for item in items)


class JsonMixin:
    def to_json(self):
        public = {k: v for k, v in vars(self).items() if not k.startswith("_")}
        return json.dumps(public, sort_keys=True)


class User(JsonMixin):
    def __init__(self, name, age):
        self.name = name
        self.age = age
        self._token = "secret"


class CaseInsensitiveDict(UserDict):
    def __setitem__(self, key, value):
        self.data[key.lower()] = value

    def __getitem__(self, key):
        return self.data[key.lower()]

    def __delitem__(self, key):
        del self.data[key.lower()]

    def __contains__(self, key):
        return key.lower() in self.data
