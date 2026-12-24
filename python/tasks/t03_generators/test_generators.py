import itertools
import types
import unittest

from . import chunked, read_records, sliding_window, take_while_sum


class ChunkedTests(unittest.TestCase):
    def test_splits_with_short_tail(self):
        self.assertEqual(list(chunked(range(7), 3)), [[0, 1, 2], [3, 4, 5], [6]])

    def test_exact_multiple_and_empty(self):
        self.assertEqual(list(chunked(range(4), 2)), [[0, 1], [2, 3]])
        self.assertEqual(list(chunked([], 3)), [])

    def test_size_larger_than_data(self):
        self.assertEqual(list(chunked("ab", 10)), [["a", "b"]])

    def test_is_lazy_and_works_on_infinite_input(self):
        result = chunked(itertools.count(), 2)
        self.assertIsInstance(result, types.GeneratorType)
        self.assertEqual(list(itertools.islice(result, 3)), [[0, 1], [2, 3], [4, 5]])

    def test_validates_size_immediately(self):
        with self.assertRaises(ValueError):
            chunked([1], 0)


class SlidingWindowTests(unittest.TestCase):
    def test_windows(self):
        self.assertEqual(list(sliding_window([1, 2, 3, 4], 2)), [(1, 2), (2, 3), (3, 4)])
        self.assertEqual(list(sliding_window("abc", 3)), [("a", "b", "c")])
        self.assertEqual(list(sliding_window([1], 1)), [(1,)])

    def test_short_input_gives_nothing(self):
        self.assertEqual(list(sliding_window([1, 2], 3)), [])
        self.assertEqual(list(sliding_window([], 1)), [])

    def test_infinite_input(self):
        windows = itertools.islice(sliding_window(itertools.count(), 3), 2)
        self.assertEqual(list(windows), [(0, 1, 2), (1, 2, 3)])

    def test_validates_size_immediately(self):
        with self.assertRaises(ValueError):
            sliding_window([1], 0)


class TakeWhileSumTests(unittest.TestCase):
    def test_stops_before_exceeding(self):
        self.assertEqual(list(take_while_sum([1, 2, 3, 4], 6)), [1, 2, 3])
        self.assertEqual(list(take_while_sum([5, 5, 5], 10)), [5, 5])

    def test_limit_smaller_than_first(self):
        self.assertEqual(list(take_while_sum([5], 4)), [])

    def test_does_not_read_the_source_further(self):
        read = []

        def source():
            for n in [3, 4, 5, 6]:
                read.append(n)
                yield n

        self.assertEqual(list(take_while_sum(source(), 8)), [3, 4])
        self.assertEqual(read, [3, 4, 5])

    def test_infinite_source(self):
        self.assertEqual(list(take_while_sum(itertools.repeat(2), 7)), [2, 2, 2])


class ReadRecordsTests(unittest.TestCase):
    def test_parses_and_skips_garbage(self):
        lines = ["anna,30\n", "\n", "bob, 25 ", "no comma", "carl,abc", "dan,1,2", "  ,7"]
        self.assertEqual(list(read_records(lines)), [("anna", 30), ("bob", 25), ("", 7)])

    def test_is_lazy(self):
        result = read_records(iter(["a,1", "b,2"]))
        self.assertIsInstance(result, types.GeneratorType)
        self.assertEqual(next(result), ("a", 1))
