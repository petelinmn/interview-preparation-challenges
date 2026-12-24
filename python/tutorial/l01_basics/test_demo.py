"""Примеры к уроку 1. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l01_basics.test_demo -v
"""
import unittest


class Demo(unittest.TestCase):
    def test_dynamic_typing(self):
        x = 5
        self.assertIsInstance(x, int)
        x = "now a string"  # та же переменная, другое значение
        self.assertIsInstance(x, str)
        self.assertEqual(2**100, 1267650600228229401496703205376)  # int без переполнения
        self.assertEqual(1_000_000, 10**6)

    def test_division_differs_from_csharp(self):
        self.assertEqual(7 / 2, 3.5)  # / всегда вещественное
        self.assertEqual(7 // 2, 3)
        self.assertEqual(-7 // 2, -4)  # вниз, а не к нулю!
        self.assertEqual(-7 % 2, 1)  # знак как у делителя
        self.assertEqual(divmod(-7, 2), (-4, 1))
        self.assertEqual(int(-3.9), -3)  # int() отбрасывает дробную часть
        self.assertEqual(round(2.5), 2)  # банковское округление
        self.assertEqual(round(3.5), 4)

    def test_truthiness_and_chained_comparisons(self):
        for falsy in (None, 0, 0.0, "", [], {}, (), set(), False):
            self.assertFalse(falsy)
        for truthy in (1, "0", [0], " "):
            self.assertTrue(truthy)
        x = 5
        self.assertTrue(0 < x < 10)
        name = ""
        self.assertEqual(name or "anon", "anon")  # or возвращает операнд
        self.assertEqual(None or 0 or "x", "x")

    def test_conditional_expression_and_match(self):
        n = 7
        kind = "odd" if n % 2 else "even"
        self.assertEqual(kind, "odd")

        def describe(value):
            match value:
                case 0:
                    return "zero"
                case 1 | 2 | 3:
                    return "small"
                case int() if value < 0:
                    return "negative"
                case (x, y):
                    return f"pair {x},{y}"
                case str():
                    return "text"
                case _:
                    return "other"

        self.assertEqual(describe(0), "zero")
        self.assertEqual(describe(2), "small")
        self.assertEqual(describe(-5), "negative")
        self.assertEqual(describe((1, 2)), "pair 1,2")
        self.assertEqual(describe("hi"), "text")
        self.assertEqual(describe(99), "other")

    def test_loops(self):
        total = 0
        for i in range(1, 5):  # 1..4
            total += i
        self.assertEqual(total, 10)

        def first_negative(xs):
            for x in xs:
                if x < 0:
                    break
            else:  # выполнится, если break не сработал
                return None
            return x

        self.assertEqual(first_negative([3, -2, 5]), -2)
        self.assertIsNone(first_negative([1, 2]))
        self.assertEqual(list(range(10, 0, -3)), [10, 7, 4, 1])

    def test_tuples_and_unpacking(self):
        pair = (1, "a")
        n, s = pair
        self.assertEqual((n, s), (1, "a"))
        a, b = 1, 2
        a, b = b, a  # обмен без временной переменной
        self.assertEqual((a, b), (2, 1))
        first, *rest = [1, 2, 3]
        self.assertEqual((first, rest), (1, [2, 3]))

    def test_fstrings(self):
        x, name, price = 5, "ann", 3.14159
        self.assertEqual(f"{x=}", "x=5")
        self.assertEqual(f"{name!r}", "'ann'")
        self.assertEqual(f"{price:.2f}", "3.14")
        self.assertEqual(f"{x:>4}|{x:<4}|{x:^4}|", "   5|5   | 5  |")
        self.assertEqual(f"{1234567:,}", "1,234,567")
        self.assertEqual(f"{5:08b}", "00000101")

    def test_identity_vs_equality(self):
        a = [1, 2]
        b = [1, 2]
        self.assertTrue(a == b)
        self.assertFalse(a is b)  # разные объекты
        self.assertTrue(a is a)


if __name__ == "__main__":
    unittest.main()
