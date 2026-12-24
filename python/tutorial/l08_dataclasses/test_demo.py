"""Примеры к уроку 8. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l08_dataclasses.test_demo -v
"""
import unittest
from dataclasses import FrozenInstanceError, asdict, dataclass, field, fields, replace
from enum import Enum, Flag, IntEnum, auto
from typing import NamedTuple


@dataclass
class User:
    name: str
    age: int = 0
    tags: list[str] = field(default_factory=list)

    def __post_init__(self):
        self.name = self.name.strip()


@dataclass(frozen=True, order=True)
class Version:
    major: int
    minor: int = 0


class Color(Enum):
    RED = "r"
    GREEN = "g"


class Level(IntEnum):
    LOW = 1
    HIGH = 3


class Perm(Flag):
    READ = auto()
    WRITE = auto()


class Point(NamedTuple):
    x: int
    y: int = 0


class Demo(unittest.TestCase):
    def test_generated_methods(self):
        u = User("  ann ", 30)
        self.assertEqual(u, User("ann", 30))  # __eq__ по полям
        self.assertEqual(repr(u), "User(name='ann', age=30, tags=[])")
        self.assertEqual(asdict(u), {"name": "ann", "age": 30, "tags": []})
        self.assertEqual([f.name for f in fields(User)], ["name", "age", "tags"])
        self.assertEqual(User("x").age, 0)  # значение по умолчанию

    def test_default_factory_gives_separate_lists(self):
        a, b = User("a"), User("b")
        a.tags.append("t")
        self.assertEqual(b.tags, [])
        with self.assertRaises(ValueError):

            @dataclass
            class Bad:
                items: list = []  # изменяемое значение по умолчанию запрещено

    def test_frozen_order_replace_hash(self):
        v = Version(1, 2)
        with self.assertRaises(FrozenInstanceError):
            v.major = 5
        self.assertEqual(replace(v, minor=9), Version(1, 9))  # аналог `with` в C#
        self.assertLess(Version(1, 9), Version(2, 0))  # order=True
        self.assertEqual(len({Version(1), Version(1, 0)}), 1)  # frozen -> хешируется
        self.assertEqual(sorted([Version(2), Version(1, 5)])[0], Version(1, 5))

    def test_enum_basics(self):
        self.assertEqual(Color("r"), Color.RED)  # по значению
        self.assertEqual(Color["GREEN"], Color.GREEN)  # по имени
        self.assertEqual((Color.RED.name, Color.RED.value), ("RED", "r"))
        self.assertEqual(list(Color), [Color.RED, Color.GREEN])
        self.assertIs(Color("g"), Color.GREEN)  # единственный экземпляр
        with self.assertRaises(ValueError):
            Color("zzz")
        with self.assertRaises(KeyError):
            Color["ZZZ"]
        self.assertEqual({Color.RED: 1}[Color.RED], 1)
        self.assertNotEqual(Color.RED, "r")  # обычный Enum не равен значению

    def test_intenum_and_flag(self):
        self.assertTrue(Level.HIGH > Level.LOW)
        self.assertEqual(Level.HIGH + 1, 4)
        self.assertEqual(Level(3), Level.HIGH)
        rw = Perm.READ | Perm.WRITE
        self.assertTrue(Perm.READ in rw)
        self.assertEqual((rw & Perm.WRITE), Perm.WRITE)

    def test_namedtuple(self):
        p = Point(1)
        self.assertEqual(p, (1, 0))  # это кортеж
        x, y = p
        self.assertEqual((x, y, p.x, p[1]), (1, 0, 1, 0))
        self.assertEqual(p._replace(y=5), Point(1, 5))
        self.assertEqual(p._asdict(), {"x": 1, "y": 0})
        with self.assertRaises(AttributeError):
            p.x = 3

    def test_annotations_are_not_checked(self):
        u = User(name=" 5 ", age="not an int")  # type: ignore[arg-type]
        self.assertEqual(u.age, "not an int")  # dataclass типы не проверяет


if __name__ == "__main__":
    unittest.main()
