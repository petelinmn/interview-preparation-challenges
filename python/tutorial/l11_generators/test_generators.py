import inspect
import itertools
import unittest

from . import Countdown, chunked, fib, flatten, interleave, take, windowed


class FibTests(unittest.TestCase):
    def test_first_values(self):
        self.assertEqual(take(10, fib()), [0, 1, 1, 2, 3, 5, 8, 13, 21, 34])

    def test_is_a_generator_and_lazy(self):
        self.assertTrue(inspect.isgenerator(fib()))
        g = fib()
        self.assertEqual((next(g), next(g), next(g)), (0, 1, 1))

    def test_independent_instances(self):
        a, b = fib(), fib()
        next(a)
        next(a)
        self.assertEqual(next(b), 0)

    def test_big_values_do_not_overflow(self):
        value = list(itertools.islice(fib(), 200))[-1]
        self.assertEqual(value, 173402521172797813159685037284371942044301)


class TakeTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(take(3, range(10)), [0, 1, 2])
        self.assertEqual(take(5, [1, 2]), [1, 2])
        self.assertEqual(take(0, [1]), [])
        self.assertEqual(take(-1, [1]), [])
        self.assertEqual(take(2, "abc"), ["a", "b"])

    def test_does_not_over_consume(self):
        it = iter(range(10))
        take(3, it)
        self.assertEqual(next(it), 3)

    def test_zero_does_not_touch_the_source(self):
        it = iter([1, 2])
        take(0, it)
        self.assertEqual(next(it), 1)


class ChunkedTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(list(chunked("abcde", 2)), [["a", "b"], ["c", "d"], ["e"]])
        self.assertEqual(list(chunked([1, 2, 3, 4], 2)), [[1, 2], [3, 4]])
        self.assertEqual(list(chunked([], 3)), [])
        self.assertEqual(list(chunked([1, 2], 5)), [[1, 2]])

    def test_lazy_with_infinite_source(self):
        gen = chunked(itertools.count(), 3)
        self.assertEqual(next(gen), [0, 1, 2])
        self.assertEqual(next(gen), [3, 4, 5])

    def test_invalid_size(self):
        for n in (0, -2):
            with self.subTest(n=n), self.assertRaises(ValueError):
                list(chunked([1], n))

    def test_works_with_one_shot_iterators(self):
        self.assertEqual(list(chunked(iter("abcd"), 3)), [["a", "b", "c"], ["d"]])


class WindowedTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(list(windowed([1, 2, 3, 4], 3)), [(1, 2, 3), (2, 3, 4)])
        self.assertEqual(list(windowed("abc", 1)), [("a",), ("b",), ("c",)])
        self.assertEqual(list(windowed([1, 2], 3)), [])
        self.assertEqual(list(windowed([], 2)), [])

    def test_windows_are_independent_tuples(self):
        w = list(windowed([1, 2, 3], 2))
        self.assertEqual(w, [(1, 2), (2, 3)])
        self.assertTrue(all(isinstance(x, tuple) for x in w))

    def test_lazy(self):
        gen = windowed(itertools.count(), 2)
        self.assertEqual((next(gen), next(gen)), ((0, 1), (1, 2)))

    def test_invalid_size(self):
        with self.assertRaises(ValueError):
            list(windowed([1], 0))


class FlattenTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(list(flatten([1, [2, [3, (4,)]], 5])), [1, 2, 3, 4, 5])
        self.assertEqual(list(flatten([])), [])
        self.assertEqual(list(flatten([[], [[]]])), [])
        self.assertEqual(list(flatten([1, 2])), [1, 2])

    def test_strings_are_atoms(self):
        self.assertEqual(list(flatten(["ab", ["c"]])), ["ab", "c"])
        self.assertEqual(list(flatten([b"xy", ("z",)])), [b"xy", "z"])

    def test_is_a_lazy_generator(self):
        self.assertTrue(inspect.isgenerator(flatten([1])))
        gen = flatten([1, [2]])
        self.assertEqual(next(gen), 1)

    def test_deep_nesting(self):
        nested = [0]
        for i in range(1, 200):
            nested = [nested, i]
        self.assertEqual(sorted(flatten(nested)), list(range(200)))


class InterleaveTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(list(interleave([1, 2, 3], "ab")), [1, "a", 2, "b", 3])
        self.assertEqual(list(interleave([1], [2], [3])), [1, 2, 3])
        self.assertEqual(list(interleave()), [])
        self.assertEqual(list(interleave([], [])), [])
        self.assertEqual(list(interleave([], "xy")), ["x", "y"])

    def test_with_generators_and_infinite(self):
        gen = interleave(itertools.count(), itertools.repeat("x"))
        self.assertEqual([next(gen) for _ in range(4)], [0, "x", 1, "x"])

    def test_one_shot_iterators(self):
        self.assertEqual(list(interleave(iter([1, 2]), iter([3, 4]))), [1, 3, 2, 4])


class CountdownTests(unittest.TestCase):
    def test_iteration(self):
        self.assertEqual(list(Countdown(3)), [3, 2, 1])
        self.assertEqual(list(Countdown(1)), [1])

    def test_empty_for_non_positive(self):
        self.assertEqual(list(Countdown(0)), [])
        self.assertEqual(list(Countdown(-3)), [])

    def test_is_its_own_iterator(self):
        c = Countdown(2)
        self.assertIs(iter(c), c)
        self.assertEqual(next(c), 2)
        self.assertEqual(next(c), 1)
        with self.assertRaises(StopIteration):
            next(c)

    def test_exhausted_stays_empty(self):
        c = Countdown(2)
        self.assertEqual(list(c), [2, 1])
        self.assertEqual(list(c), [])

    def test_works_in_builtins(self):
        self.assertEqual(sum(Countdown(4)), 10)
        self.assertEqual(sorted(Countdown(3)), [1, 2, 3])
        a, b = Countdown(2)
        self.assertEqual((a, b), (2, 1))


if __name__ == "__main__":
    unittest.main()
