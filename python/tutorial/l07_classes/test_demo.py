"""Примеры к уроку 7. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l07_classes.test_demo -v
"""
import unittest
from functools import total_ordering


class Point:
    """Точка с __repr__, ==, хешем и операторами."""

    def __init__(self, x, y):
        self.x = x
        self.y = y

    def __repr__(self):
        return f"Point({self.x!r}, {self.y!r})"

    def __eq__(self, other):
        if not isinstance(other, Point):
            return NotImplemented
        return (self.x, self.y) == (other.x, other.y)

    def __hash__(self):
        return hash((self.x, self.y))

    def __add__(self, other):
        if not isinstance(other, Point):
            return NotImplemented
        return Point(self.x + other.x, self.y + other.y)


class Circle:
    def __init__(self, radius):
        self._radius = radius  # «внутренний» атрибут

    @property
    def radius(self):
        return self._radius

    @radius.setter
    def radius(self, value):
        if value < 0:
            raise ValueError("radius must be >= 0")
        self._radius = value

    @property
    def area(self):  # без сеттера: только чтение
        return 3 * self._radius**2

    @classmethod
    def unit(cls):
        return cls(1)

    @staticmethod
    def is_valid_radius(value):
        return value >= 0


@total_ordering
class Version:
    def __init__(self, major, minor):
        self.major, self.minor = major, minor

    def __eq__(self, other):
        return (self.major, self.minor) == (other.major, other.minor)

    def __lt__(self, other):
        return (self.major, self.minor) < (other.major, other.minor)


class Bag:
    shared = []  # атрибут КЛАССА: один на все экземпляры

    def __init__(self):
        self.own = []  # атрибут экземпляра


class Demo(unittest.TestCase):
    def test_repr_eq_hash_ops(self):
        a, b = Point(1, 2), Point(1, 2)
        self.assertEqual(repr(a), "Point(1, 2)")
        self.assertEqual(a, b)
        self.assertIsNot(a, b)
        self.assertEqual(len({a, b}), 1)  # одинаковый hash и ==
        self.assertEqual(a + b, Point(2, 4))
        self.assertNotEqual(a, "not a point")
        with self.assertRaises(TypeError):
            a + 1  # NotImplemented у обоих операндов -> TypeError

    def test_properties(self):
        c = Circle(2)
        self.assertEqual((c.radius, c.area), (2, 12))
        c.radius = 3
        self.assertEqual(c.area, 27)
        with self.assertRaises(ValueError):
            c.radius = -1
        with self.assertRaises(AttributeError):
            c.area = 5  # свойство только для чтения

    def test_classmethod_staticmethod(self):
        self.assertEqual(Circle.unit().radius, 1)
        self.assertTrue(Circle.is_valid_radius(0))
        self.assertFalse(Circle.is_valid_radius(-1))

    def test_total_ordering(self):
        self.assertTrue(Version(1, 2) < Version(1, 10))
        self.assertTrue(Version(2, 0) >= Version(1, 99))  # >= выведен автоматически
        self.assertEqual(sorted([Version(2, 0), Version(1, 5)])[0].major, 1)

    def test_class_vs_instance_attributes(self):
        a, b = Bag(), Bag()
        a.shared.append(1)
        a.own.append(1)
        self.assertEqual(b.shared, [1])  # общий!
        self.assertEqual(b.own, [])

    def test_no_real_privacy(self):
        class Secret:
            def __init__(self):
                self._internal = 1
                self.__mangled = 2

        s = Secret()
        self.assertEqual(s._internal, 1)  # доступно, это лишь соглашение
        self.assertEqual(s._Secret__mangled, 2)  # искажённое имя
        with self.assertRaises(AttributeError):
            s.__mangled  # noqa: B018

    def test_dynamic_attributes_and_slots(self):
        class Free:
            pass

        f = Free()
        f.anything = 1  # атрибуты можно добавлять на лету
        self.assertEqual(f.anything, 1)

        class Tight:
            __slots__ = ("x",)

            def __init__(self):
                self.x = 1

        with self.assertRaises(AttributeError):
            Tight().y = 2

    def test_str_vs_repr(self):
        class P:
            def __repr__(self):
                return "P()"

        self.assertEqual(str(P()), "P()")  # без __str__ используется __repr__
        self.assertEqual(f"{P()!r}", "P()")

    def test_duck_typing_on_dunder(self):
        class Playlist:
            def __init__(self, *songs):
                self._songs = list(songs)

            def __len__(self):
                return len(self._songs)

            def __getitem__(self, i):
                return self._songs[i]

            def __contains__(self, s):
                return s in self._songs

        p = Playlist("a", "b", "c")
        self.assertEqual((len(p), p[1], "c" in p), (3, "b", True))
        self.assertEqual(list(p), ["a", "b", "c"])  # итерация через __getitem__
        self.assertEqual(p[-1], "c")


if __name__ == "__main__":
    unittest.main()
