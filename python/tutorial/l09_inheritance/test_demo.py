"""Примеры к уроку 9. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l09_inheritance.test_demo -v
"""
import unittest
from abc import ABC, abstractmethod
from collections import UserDict
from typing import Protocol, runtime_checkable


class Animal:
    def __init__(self, name):
        self.name = name

    def speak(self):
        return f"{self.name} makes {self.sound()}"

    def sound(self):
        return "a sound"


class Dog(Animal):
    def __init__(self, name, trick):
        super().__init__(name)  # явный вызов базового конструктора
        self.trick = trick

    def sound(self):  # «override»: просто то же имя
        return "woof"


class Shape(ABC):
    @abstractmethod
    def area(self):
        ...

    def describe(self):
        return f"{type(self).__name__} with area {self.area()}"


class Sq(Shape):
    def __init__(self, s):
        self.s = s

    def area(self):
        return self.s**2


@runtime_checkable
class Closeable(Protocol):
    def close(self) -> None: ...


class A:
    def who(self):
        return ["A"]


class B(A):
    def who(self):
        return ["B"] + super().who()


class C(A):
    def who(self):
        return ["C"] + super().who()


class D(B, C):
    def who(self):
        return ["D"] + super().who()


class Demo(unittest.TestCase):
    def test_basic_inheritance(self):
        d = Dog("Rex", "sit")
        self.assertEqual(d.speak(), "Rex makes woof")  # speak унаследован, sound переопределён
        self.assertEqual(Animal("x").speak(), "x makes a sound")
        self.assertIsInstance(d, Animal)
        self.assertTrue(issubclass(Dog, Animal))
        self.assertFalse(isinstance(Animal("x"), Dog))

    def test_abstract_class(self):
        with self.assertRaises(TypeError):
            Shape()  # нельзя создать абстрактный класс
        self.assertEqual(Sq(3).describe(), "Sq with area 9")

        class Incomplete(Shape):
            pass

        with self.assertRaises(TypeError):
            Incomplete()  # abstractmethod не реализован

    def test_duck_typing(self):
        class Duck:
            def quack(self):
                return "quack"

        class Robot:
            def quack(self):
                return "beep"

        def make_noise(things):
            return [t.quack() for t in things]  # никакого общего базового класса

        self.assertEqual(make_noise([Duck(), Robot()]), ["quack", "beep"])
        with self.assertRaises(AttributeError):
            make_noise([42])

    def test_protocol_runtime_check(self):
        class File:
            def close(self):
                pass

        self.assertIsInstance(File(), Closeable)  # структурная проверка: метод есть
        self.assertNotIsInstance(42, Closeable)

    def test_mro_and_super_chain(self):
        self.assertEqual(D().who(), ["D", "B", "C", "A"])  # super() идёт по MRO
        self.assertEqual([c.__name__ for c in D.__mro__], ["D", "B", "C", "A", "object"])

    def test_mixin(self):
        class ReprMixin:
            def __repr__(self):
                fields = ", ".join(f"{k}={v!r}" for k, v in vars(self).items())
                return f"{type(self).__name__}({fields})"

        class Base:
            def __init__(self, x):
                self.x = x

        class Thing(ReprMixin, Base):
            pass

        self.assertEqual(repr(Thing(5)), "Thing(x=5)")

    def test_subclassing_dict_is_a_trap(self):
        class LoudDict(dict):
            def __setitem__(self, k, v):
                super().__setitem__(k, str(v).upper())

        d = LoudDict()
        d["a"] = "x"
        d.update(b="y")  # update НЕ вызывает __setitem__ у dict
        self.assertEqual(d, {"a": "X", "b": "y"})

        class LoudUserDict(UserDict):
            def __setitem__(self, k, v):
                super().__setitem__(k, str(v).upper())

        u = LoudUserDict()
        u["a"] = "x"
        u.update(b="y")
        self.assertEqual(dict(u), {"a": "X", "b": "Y"})  # UserDict ведёт себя ожидаемо

    def test_bool_is_int(self):
        self.assertTrue(isinstance(True, int))
        self.assertEqual(True + True, 2)

    def test_class_attributes_and_super_in_classmethod(self):
        class Base:
            registry = []

            @classmethod
            def create(cls):
                obj = cls()
                cls.registry.append(type(obj).__name__)
                return obj

        class Child(Base):
            pass

        Child.create()
        Base.create()
        self.assertEqual(Base.registry, ["Child", "Base"])  # registry общий


if __name__ == "__main__":
    unittest.main()
