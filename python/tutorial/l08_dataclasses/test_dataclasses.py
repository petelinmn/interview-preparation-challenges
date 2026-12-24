import dataclasses
import unittest
from enum import Enum, IntEnum

from . import Color, Money, Priority, Task, Version, most_urgent


class MoneyTests(unittest.TestCase):
    def test_defaults_and_equality(self):
        self.assertEqual(Money(1234), Money(1234, "USD"))
        self.assertNotEqual(Money(1234, "EUR"), Money(1234, "USD"))
        self.assertTrue(dataclasses.is_dataclass(Money))

    def test_is_frozen_and_hashable(self):
        m = Money(100)
        with self.assertRaises(dataclasses.FrozenInstanceError):
            m.amount_cents = 5
        self.assertEqual(len({Money(1), Money(1), Money(2)}), 2)

    def test_ordering(self):
        self.assertLess(Money(1), Money(2))
        self.assertEqual(sorted([Money(5), Money(-1), Money(3)])[0], Money(-1))

    def test_add(self):
        self.assertEqual(Money(100).add(Money(250)), Money(350))
        with self.assertRaises(ValueError):
            Money(1, "USD").add(Money(1, "EUR"))

    def test_str(self):
        cases = [(1234, "12.34 USD"), (5, "0.05 USD"), (0, "0.00 USD"), (-5, "-0.05 USD"), (-1234, "-12.34 USD"), (100000, "1000.00 USD")]
        for cents, want in cases:
            with self.subTest(cents=cents):
                self.assertEqual(str(Money(cents)), want)
        self.assertEqual(str(Money(100, "EUR")), "1.00 EUR")


class TaskTests(unittest.TestCase):
    def test_fields_and_defaults(self):
        t = Task(1, "write")
        self.assertEqual((t.id, t.title, t.tags, t.done), (1, "write", [], False))
        self.assertEqual(Task(1, "a", ["x"], True).tags, ["x"])
        self.assertTrue(dataclasses.is_dataclass(Task))

    def test_tags_not_shared(self):
        a, b = Task(1, "a"), Task(2, "b")
        a.tags.append("x")
        self.assertEqual(b.tags, [])

    def test_title_is_stripped_and_validated(self):
        self.assertEqual(Task(1, "  hello \n").title, "hello")
        for bad in ("", "   ", "\t\n"):
            with self.subTest(title=bad), self.assertRaises(ValueError):
                Task(1, bad)

    def test_mutable_and_comparable(self):
        t = Task(1, "x")
        t.done = True
        self.assertEqual(t, Task(1, "x", [], True))
        self.assertEqual(dataclasses.asdict(t)["done"], True)


class ColorTests(unittest.TestCase):
    def test_is_enum_with_values(self):
        self.assertTrue(issubclass(Color, Enum))
        self.assertEqual([c.value for c in Color], ["r", "g", "b"])
        self.assertEqual(Color("g"), Color.GREEN)
        self.assertEqual(Color["BLUE"].value, "b")

    def test_parse(self):
        cases = [("red", Color.RED), ("RED", Color.RED), ("r", Color.RED), (" Green ", Color.GREEN), ("B", Color.BLUE)]
        for text, want in cases:
            with self.subTest(text=text):
                self.assertIs(Color.parse(text), want)

    def test_parse_errors(self):
        for bad in ("", "x", "reddish", "rg"):
            with self.subTest(text=bad), self.assertRaises(ValueError):
                Color.parse(bad)


class PriorityTests(unittest.TestCase):
    def test_is_intenum(self):
        self.assertTrue(issubclass(Priority, IntEnum))
        self.assertTrue(Priority.HIGH > Priority.MEDIUM > Priority.LOW)
        self.assertEqual(Priority.HIGH, 3)
        self.assertIs(Priority(2), Priority.MEDIUM)

    def test_most_urgent(self):
        self.assertIs(most_urgent([Priority.LOW, Priority.HIGH, Priority.MEDIUM]), Priority.HIGH)
        self.assertIs(most_urgent([Priority.LOW]), Priority.LOW)
        self.assertIsNone(most_urgent([]))
        self.assertIs(most_urgent(iter([Priority.MEDIUM, Priority.LOW])), Priority.MEDIUM)


class VersionTests(unittest.TestCase):
    def test_is_tuple(self):
        v = Version(1, 2, 3)
        self.assertIsInstance(v, tuple)
        major, minor, patch = v
        self.assertEqual((major, minor, patch, v.minor), (1, 2, 3, 2))
        self.assertEqual(Version(1, 2), Version(1, 2, 0))

    def test_parse(self):
        self.assertEqual(Version.parse("1.2.3"), Version(1, 2, 3))
        self.assertEqual(Version.parse("1.2"), Version(1, 2, 0))
        self.assertEqual(Version.parse("10.20.30"), Version(10, 20, 30))

    def test_parse_errors(self):
        for bad in ("", "1", "1.2.3.4", "1.x.3", "a.b", "1..2"):
            with self.subTest(text=bad), self.assertRaises(ValueError):
                Version.parse(bad)

    def test_str_and_order(self):
        self.assertEqual(str(Version(1, 2)), "1.2.0")
        self.assertEqual(str(Version.parse("3.4.5")), "3.4.5")
        self.assertLess(Version(1, 2, 3), Version(1, 10, 0))
        self.assertEqual(max(Version(1, 9), Version(1, 10)), Version(1, 10))


if __name__ == "__main__":
    unittest.main()
