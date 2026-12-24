import unittest

from . import LRUCache, group_anagrams, k_smallest, merge_sorted, sliding_max, top_n_words


class TopNWordsTests(unittest.TestCase):
    def test_basic_and_tie_break(self):
        self.assertEqual(top_n_words("b a b c a b", 2), [("b", 3), ("a", 2)])
        self.assertEqual(top_n_words("zeta alpha mid", 3), [("alpha", 1), ("mid", 1), ("zeta", 1)])  # алфавит при равенстве

    def test_case_and_punctuation(self):
        self.assertEqual(top_n_words("Go, go! GO? rust.", 5), [("go", 3), ("rust", 1)])
        self.assertEqual(top_n_words("Привет привет МИР", 1), [("привет", 2)])

    def test_edge_cases(self):
        self.assertEqual(top_n_words("a b", 0), [])
        self.assertEqual(top_n_words("a b", -1), [])
        self.assertEqual(top_n_words("", 3), [])
        self.assertEqual(top_n_words("!!! ...", 3), [])
        self.assertEqual(top_n_words("a b", 10), [("a", 1), ("b", 1)])

    def test_digits_are_part_of_words_underscore_is_not(self):
        self.assertEqual(top_n_words("a1 a1 b_c", 3), [("a1", 2), ("b", 1), ("c", 1)])


class GroupAnagramsTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(group_anagrams(["listen", "Silent", "cat", "enlist"]), [["listen", "Silent", "enlist"], ["cat"]])
        self.assertEqual(group_anagrams(["a", "a"]), [["a", "a"]])
        self.assertEqual(group_anagrams([]), [])
        self.assertEqual(group_anagrams(["ab", "cd", "ba", "dc"]), [["ab", "ba"], ["cd", "dc"]])

    def test_order_of_groups_is_first_appearance(self):
        self.assertEqual(group_anagrams(["z", "a", "z"]), [["z", "z"], ["a"]])


class MergeSortedTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(merge_sorted([1, 4], [2, 3], [0]), [0, 1, 2, 3, 4])
        self.assertEqual(merge_sorted(), [])
        self.assertEqual(merge_sorted([], [1]), [1])
        self.assertEqual(merge_sorted([1, 1], [1]), [1, 1, 1])
        self.assertEqual(merge_sorted("ac", "bd"), ["a", "b", "c", "d"])

    def test_returns_list(self):
        self.assertIsInstance(merge_sorted([1], [2]), list)


class KSmallestTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(k_smallest([5, 1, 4, 2, 2], 3), [1, 2, 2])
        self.assertEqual(k_smallest([3, 1], 10), [1, 3])
        self.assertEqual(k_smallest([1, 2], 0), [])
        self.assertEqual(k_smallest([1, 2], -3), [])
        self.assertEqual(k_smallest([], 2), [])

    def test_input_not_modified(self):
        xs = [3, 1, 2]
        k_smallest(xs, 2)
        self.assertEqual(xs, [3, 1, 2])


class SlidingMaxTests(unittest.TestCase):
    def test_classic(self):
        self.assertEqual(sliding_max([1, 3, -1, -3, 5, 3, 6, 7], 3), [3, 3, 5, 5, 6, 7])

    def test_edge_cases(self):
        self.assertEqual(sliding_max([1, 2, 3], 1), [1, 2, 3])
        self.assertEqual(sliding_max([1, 2, 3], 3), [3])
        self.assertEqual(sliding_max([1, 2], 3), [])
        self.assertEqual(sliding_max([1, 2], 0), [])
        self.assertEqual(sliding_max([], 1), [])
        self.assertEqual(sliding_max([5, 5, 5], 2), [5, 5])
        self.assertEqual(sliding_max([9, 8, 7, 6], 2), [9, 8, 7])

    def test_matches_naive_on_random_data(self):
        import random

        rng = random.Random(7)
        xs = [rng.randint(-50, 50) for _ in range(200)]
        for k in (1, 2, 5, 17, 200):
            want = [max(xs[i : i + k]) for i in range(len(xs) - k + 1)]
            self.assertEqual(sliding_max(xs, k), want, k)

    def test_is_linear_enough(self):
        xs = list(range(200_000))
        self.assertEqual(sliding_max(xs, 1000)[-1], 199_999)  # O(n*k) здесь не уложился бы по времени


class LRUCacheTests(unittest.TestCase):
    def test_basic_get_put(self):
        c = LRUCache(2)
        c.put("a", 1)
        c.put("b", 2)
        self.assertEqual((c.get("a"), c.get("b"), c.get("zzz"), c.get("zzz", 0)), (1, 2, None, 0))
        self.assertEqual(len(c), 2)

    def test_evicts_least_recently_used(self):
        c = LRUCache(2)
        c.put("a", 1)
        c.put("b", 2)
        c.get("a")  # теперь «b» самый старый
        c.put("c", 3)
        self.assertNotIn("b", c)
        self.assertEqual(c.keys(), ["a", "c"])
        self.assertEqual(len(c), 2)

    def test_put_existing_updates_and_refreshes(self):
        c = LRUCache(2)
        c.put("a", 1)
        c.put("b", 2)
        c.put("a", 10)  # обновили и освежили
        c.put("c", 3)  # вытесняется «b»
        self.assertEqual(c.get("a"), 10)
        self.assertNotIn("b", c)
        self.assertEqual(len(c), 2)

    def test_contains_does_not_refresh(self):
        c = LRUCache(2)
        c.put("a", 1)
        c.put("b", 2)
        self.assertIn("a", c)  # не должно менять порядок
        c.put("c", 3)  # вытесняется «a», раз проверка in его не освежила
        self.assertNotIn("a", c)
        self.assertEqual(c.keys(), ["b", "c"])

    def test_missing_get_does_not_change_order(self):
        c = LRUCache(2)
        c.put("a", 1)
        c.put("b", 2)
        c.get("nope")
        self.assertEqual(c.keys(), ["a", "b"])

    def test_capacity_one_and_falsy_values(self):
        c = LRUCache(1)
        c.put("a", 0)
        self.assertEqual(c.get("a", "dflt"), 0)  # 0 — значение, а не отсутствие
        c.put("b", None)
        self.assertNotIn("a", c)
        self.assertIn("b", c)
        self.assertEqual(len(c), 1)

    def test_invalid_capacity(self):
        for bad in (0, -1):
            with self.subTest(capacity=bad), self.assertRaises(ValueError):
                LRUCache(bad)


if __name__ == "__main__":
    unittest.main()
