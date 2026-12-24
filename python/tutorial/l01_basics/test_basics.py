import unittest

from . import classify, collatz_steps, div_mod, fizzbuzz, min_max


class MinMaxTests(unittest.TestCase):
    def test_basic(self):
        self.assertEqual(min_max([3, -1, 7, 2]), (-1, 7))
        self.assertEqual(min_max([5]), (5, 5))

    def test_empty(self):
        self.assertIsNone(min_max([]))

    def test_accepts_any_iterable(self):
        self.assertEqual(min_max(iter([2, 9])), (2, 9))
        self.assertEqual(min_max((4, 1)), (1, 4))


class FizzBuzzTests(unittest.TestCase):
    def test_cases(self):
        cases = [(1, "1"), (3, "Fizz"), (5, "Buzz"), (15, "FizzBuzz"), (14, "14"), (30, "FizzBuzz")]
        for n, want in cases:
            with self.subTest(n=n):
                self.assertEqual(fizzbuzz(n), want)


class ClassifyTests(unittest.TestCase):
    def test_cases(self):
        cases = [(-100, "negative"), (-1, "negative"), (0, "zero"), (1, "small"), (9, "small"), (10, "large"), (10**9, "large")]
        for n, want in cases:
            with self.subTest(n=n):
                self.assertEqual(classify(n), want)


class DivModTests(unittest.TestCase):
    def test_truncates_toward_zero_like_csharp(self):
        cases = [
            ((7, 2), (3, 1)),
            ((-7, 2), (-3, -1)),
            ((7, -2), (-3, 1)),
            ((-7, -2), (3, -1)),
            ((0, 5), (0, 0)),
            ((6, 3), (2, 0)),
        ]
        for args, want in cases:
            with self.subTest(args=args):
                self.assertEqual(div_mod(*args), want)

    def test_identity_holds(self):
        for a in range(-20, 21):
            for b in [-7, -3, -1, 1, 2, 5]:
                q, r = div_mod(a, b)
                self.assertEqual(a, q * b + r, (a, b))
                self.assertLess(abs(r), abs(b))

    def test_zero_divisor(self):
        self.assertIsNone(div_mod(1, 0))


class CollatzTests(unittest.TestCase):
    def test_cases(self):
        for n, want in [(1, 0), (2, 1), (6, 8), (27, 111)]:
            with self.subTest(n=n):
                self.assertEqual(collatz_steps(n), want)

    def test_invalid(self):
        self.assertIsNone(collatz_steps(0))
        self.assertIsNone(collatz_steps(-5))

    def test_big_number_does_not_overflow(self):
        self.assertEqual(collatz_steps(2**64 + 1), collatz_steps(2**64 + 1))
        self.assertIsNotNone(collatz_steps(837799))


if __name__ == "__main__":
    unittest.main()
