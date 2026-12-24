import unittest

from . import chunk, dedup_consecutive, flatten_once, insert_sorted, moving_sums, rotate, second_largest


class ChunkTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(chunk([1, 2, 3, 4, 5], 2), [[1, 2], [3, 4], [5]])
        self.assertEqual(chunk([1, 2], 5), [[1, 2]])
        self.assertEqual(chunk([], 3), [])
        self.assertEqual(chunk([1, 2, 3], 1), [[1], [2], [3]])

    def test_invalid_size(self):
        for n in (0, -1):
            with self.subTest(n=n), self.assertRaises(ValueError):
                chunk([1], n)

    def test_does_not_alias_input(self):
        src = [1, 2, 3, 4]
        result = chunk(src, 2)
        result[0].append(99)
        self.assertEqual(src, [1, 2, 3, 4])


class RotateTests(unittest.TestCase):
    def test_cases(self):
        for k, want in [(0, [1, 2, 3, 4]), (1, [2, 3, 4, 1]), (4, [1, 2, 3, 4]), (6, [3, 4, 1, 2]), (-1, [4, 1, 2, 3])]:
            with self.subTest(k=k):
                self.assertEqual(rotate([1, 2, 3, 4], k), want)

    def test_empty_and_original_untouched(self):
        self.assertEqual(rotate([], 3), [])
        src = [1, 2, 3]
        out = rotate(src, 1)
        self.assertEqual(src, [1, 2, 3])
        self.assertIsNot(out, src)
        self.assertEqual(rotate(src, 0), [1, 2, 3])
        self.assertIsNot(rotate(src, 0), src)


class DedupTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(dedup_consecutive([1, 1, 2, 1, 1]), [1, 2, 1])
        self.assertEqual(dedup_consecutive([]), [])
        self.assertEqual(dedup_consecutive([5, 5, 5]), [5])
        self.assertEqual(dedup_consecutive("aabbba"), ["a", "b", "a"])


class MovingSumsTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(moving_sums([1, 2, 3, 4], 2), [3, 5, 7])
        self.assertEqual(moving_sums([1, 2, 3, 4], 4), [10])
        self.assertEqual(moving_sums([1, 2, 3, 4], 1), [1, 2, 3, 4])

    def test_invalid_windows(self):
        self.assertEqual(moving_sums([1, 2], 3), [])
        self.assertEqual(moving_sums([1, 2], 0), [])
        self.assertEqual(moving_sums([1, 2], -1), [])
        self.assertEqual(moving_sums([], 1), [])


class InsertSortedTests(unittest.TestCase):
    def test_in_place(self):
        xs = [1, 3, 5]
        result = insert_sorted(xs, 4)
        self.assertIsNone(result)
        self.assertEqual(xs, [1, 3, 4, 5])
        insert_sorted(xs, 0)
        insert_sorted(xs, 9)
        self.assertEqual(xs, [0, 1, 3, 4, 5, 9])

    def test_empty_and_duplicates_after_equal(self):
        xs = []
        insert_sorted(xs, 7)
        self.assertEqual(xs, [7])

        class Tagged:
            def __init__(self, key, tag):
                self.key, self.tag = key, tag

            def __lt__(self, other):
                return self.key < other.key

        items = [Tagged(1, "old"), Tagged(1, "old2")]
        insert_sorted(items, Tagged(1, "new"))
        self.assertEqual([t.tag for t in items], ["old", "old2", "new"])


class FlattenTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(flatten_once([[1, 2], [], [3]]), [1, 2, 3])
        self.assertEqual(flatten_once([]), [])
        self.assertEqual(flatten_once([[[1], 2]]), [[1], 2])
        self.assertEqual(flatten_once(["ab", "c"]), ["a", "b", "c"])


class SecondLargestTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(second_largest([5, 5, 3]), 3)
        self.assertEqual(second_largest([1, 2, 3, 4]), 3)
        self.assertEqual(second_largest([-1, -5, -3]), -3)
        self.assertEqual(second_largest([1, 9, 9, 2]), 2)

    def test_not_enough_distinct(self):
        self.assertIsNone(second_largest([1]))
        self.assertIsNone(second_largest([2, 2]))
        self.assertIsNone(second_largest([]))


if __name__ == "__main__":
    unittest.main()
