import unittest

from . import even_squares, length_map, pairs_summing, primes_up_to, run_length, transpose


class EvenSquaresTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(even_squares([1, 2, 3, 4]), [4, 16])
        self.assertEqual(even_squares([1, 3]), [])
        self.assertEqual(even_squares([]), [])
        self.assertEqual(even_squares([-2, 0]), [4, 0])

    def test_accepts_any_iterable(self):
        self.assertEqual(even_squares(range(5)), [0, 4, 16])


class TransposeTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(transpose([[1, 2, 3], [4, 5, 6]]), [[1, 4], [2, 5], [3, 6]])
        self.assertEqual(transpose([[1], [2], [3]]), [[1, 2, 3]])
        self.assertEqual(transpose([]), [])

    def test_returns_lists_not_tuples(self):
        result = transpose([[1, 2], [3, 4]])
        self.assertTrue(all(isinstance(row, list) for row in result))

    def test_twice_is_identity(self):
        m = [[1, 2], [3, 4], [5, 6]]
        self.assertEqual(transpose(transpose(m)), m)


class LengthMapTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(length_map(["aa", "b", "aa"]), {"aa": 2, "b": 1})
        self.assertEqual(length_map([]), {})
        self.assertEqual(length_map(["привет"]), {"привет": 6})


class PairsSummingTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(pairs_summing([1, 2, 3, 4], 5), [(0, 3), (1, 2)])
        self.assertEqual(pairs_summing([2, 2, 2], 4), [(0, 1), (0, 2), (1, 2)])
        self.assertEqual(pairs_summing([1, 2], 10), [])
        self.assertEqual(pairs_summing([], 0), [])
        self.assertEqual(pairs_summing([5], 10), [])  # элемент с самим собой не считается


class PrimesTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(primes_up_to(20), [2, 3, 5, 7, 11, 13, 17, 19])
        self.assertEqual(primes_up_to(2), [2])
        self.assertEqual(primes_up_to(1), [])
        self.assertEqual(primes_up_to(-5), [])
        self.assertEqual(primes_up_to(4), [2, 3])
        self.assertEqual(len(primes_up_to(1000)), 168)


class RunLengthTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(run_length("aaabccdd"), [("a", 3), ("b", 1), ("c", 2), ("d", 2)])
        self.assertEqual(run_length("a"), [("a", 1)])
        self.assertEqual(run_length(""), [])
        self.assertEqual(run_length("abab"), [("a", 1), ("b", 1), ("a", 1), ("b", 1)])

    def test_round_trip(self):
        s = "xxyzzzz"
        self.assertEqual("".join(ch * n for ch, n in run_length(s)), s)


if __name__ == "__main__":
    unittest.main()
