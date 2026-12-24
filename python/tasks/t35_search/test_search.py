import bisect
import random
import unittest

from . import (count_in_range, find_in_rotated, first_true, isqrt_floor, lower_bound,
               min_capacity, search, upper_bound)


class BoundTests(unittest.TestCase):
    def test_against_bisect_on_random_data(self):
        rnd = random.Random(1)
        for _ in range(200):
            a = sorted(rnd.randint(0, 20) for _ in range(rnd.randint(0, 15)))
            for x in range(-1, 22):
                self.assertEqual(lower_bound(a, x), bisect.bisect_left(a, x), (a, x))
                self.assertEqual(upper_bound(a, x), bisect.bisect_right(a, x), (a, x))

    def test_edges(self):
        self.assertEqual(lower_bound([], 5), 0)
        self.assertEqual(lower_bound([1, 2, 3], 9), 3)
        self.assertEqual(upper_bound([1, 2, 2, 2, 3], 2), 4)

    def test_count_in_range(self):
        a = [1, 2, 2, 3, 5, 8, 8, 13]
        self.assertEqual(count_in_range(a, 2, 8), 6)
        self.assertEqual(count_in_range(a, 4, 4), 0)
        self.assertEqual(count_in_range(a, 0, 100), 8)
        self.assertEqual(count_in_range(a, 9, 3), 0)
        self.assertEqual(count_in_range([], 0, 5), 0)

    def test_search(self):
        a = [1, 3, 5, 7, 9]
        for i, v in enumerate(a):
            self.assertEqual(search(a, v), i)
        for missing in [0, 2, 10]:
            self.assertEqual(search(a, missing), -1)
        self.assertIn(search([2, 2, 2], 2), (0, 1, 2))
        self.assertEqual(search([], 1), -1)


class FirstTrueTests(unittest.TestCase):
    def test_boundary_and_call_count(self):
        calls = []

        def pred(n):
            calls.append(n)
            return n >= 700_000

        self.assertEqual(first_true(0, 1_000_000, pred), 700_000)
        self.assertLessEqual(len(calls), 21)

    def test_all_false_and_all_true(self):
        self.assertEqual(first_true(0, 10, lambda n: False), 10)
        self.assertEqual(first_true(0, 10, lambda n: True), 0)
        self.assertEqual(first_true(5, 5, lambda n: True), 5)

    def test_negative_ranges(self):
        self.assertEqual(first_true(-10, 10, lambda n: n * n * n >= -8), -2)


class IsqrtTests(unittest.TestCase):
    def test_small_values(self):
        for n in range(0, 2000):
            self.assertEqual(isqrt_floor(n), int(n ** 0.5) if n < 10**6 else None, n)

    def test_huge_values_are_exact(self):
        n = 10**60 + 12345
        r = isqrt_floor(n)
        self.assertTrue(r * r <= n < (r + 1) * (r + 1))
        self.assertEqual(isqrt_floor(10**40), 10**20)

    def test_negative(self):
        with self.assertRaises(ValueError):
            isqrt_floor(-1)


class CapacityTests(unittest.TestCase):
    def test_classic(self):
        self.assertEqual(min_capacity([1, 2, 3, 4, 5, 6, 7, 8, 9, 10], 5), 15)
        self.assertEqual(min_capacity([3, 2, 2, 4, 1, 4], 3), 6)
        self.assertEqual(min_capacity([1, 2, 3, 1, 1], 4), 3)

    def test_edges(self):
        self.assertEqual(min_capacity([5, 9, 2], 1), 16)
        self.assertEqual(min_capacity([5, 9, 2], 10), 9)
        self.assertEqual(min_capacity([], 3), 0)
        self.assertEqual(min_capacity([7], 1), 7)


class RotatedTests(unittest.TestCase):
    def test_all_rotations(self):
        base = [1, 3, 5, 7, 9, 11, 13]
        for k in range(len(base)):
            a = base[k:] + base[:k]
            for i, v in enumerate(a):
                self.assertEqual(find_in_rotated(a, v), i, (a, v))
            for missing in [0, 4, 14]:
                self.assertEqual(find_in_rotated(a, missing), -1)

    def test_tiny(self):
        self.assertEqual(find_in_rotated([], 1), -1)
        self.assertEqual(find_in_rotated([5], 5), 0)
        self.assertEqual(find_in_rotated([5], 3), -1)
        self.assertEqual(find_in_rotated([4, 1], 1), 1)
