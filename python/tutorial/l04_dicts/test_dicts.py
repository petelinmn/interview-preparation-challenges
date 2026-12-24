import unittest

from . import deep_get, first_repeated, group_by_len, invert_multi, merge_sum, unique_in_order, word_count


class WordCountTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(word_count("Go go GO rust  Rust\tzig"), {"go": 3, "rust": 2, "zig": 1})
        self.assertEqual(word_count(""), {})
        self.assertEqual(word_count("   "), {})

    def test_returns_plain_dict(self):
        self.assertIs(type(word_count("a a")), dict)


class GroupByLenTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(group_by_len(["bb", "a", "cc", "дд", "ddd"]), {2: ["bb", "cc", "дд"], 1: ["a"], 3: ["ddd"]})
        self.assertEqual(group_by_len([]), {})

    def test_keeps_appearance_order_inside_group(self):
        self.assertEqual(group_by_len(["z", "a", "m"])[1], ["z", "a", "m"])


class UniqueTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(unique_in_order([3, 1, 3, 2, 1]), [3, 1, 2])
        self.assertEqual(unique_in_order([]), [])
        self.assertEqual(unique_in_order([7, 7, 7]), [7])
        self.assertEqual(unique_in_order("abca"), ["a", "b", "c"])

    def test_returns_list(self):
        self.assertIsInstance(unique_in_order((1, 1)), list)


class InvertMultiTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(invert_multi({"a": 1, "b": 2, "c": 1}), {1: ["a", "c"], 2: ["b"]})
        self.assertEqual(invert_multi({}), {})

    def test_keys_are_sorted(self):
        self.assertEqual(invert_multi({"z": 0, "a": 0, "m": 0}), {0: ["a", "m", "z"]})


class MergeSumTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(merge_sum({"x": 1, "y": 2}, {"y": 10, "z": 5}), {"x": 1, "y": 12, "z": 5})
        self.assertEqual(merge_sum({}, {"a": 1}), {"a": 1})
        self.assertEqual(merge_sum({"a": 1}, {}), {"a": 1})

    def test_inputs_untouched(self):
        a, b = {"x": 1}, {"x": 2}
        merge_sum(a, b)
        self.assertEqual((a, b), ({"x": 1}, {"x": 2}))


class FirstRepeatedTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(first_repeated([2, 5, 1, 5, 2]), 5)
        self.assertEqual(first_repeated([4, 4]), 4)
        self.assertIsNone(first_repeated([1, 2, 3]))
        self.assertIsNone(first_repeated([]))

    def test_falsy_repeated_value(self):
        self.assertEqual(first_repeated([0, 1, 0]), 0)
        self.assertEqual(first_repeated(["", "a", ""]), "")


class DeepGetTests(unittest.TestCase):
    DATA = {"a": {"b": {"c": 1}, "list": [1, 2]}, "x": 5, "none": None}

    def test_found(self):
        self.assertEqual(deep_get(self.DATA, "a.b.c"), 1)
        self.assertEqual(deep_get(self.DATA, "x"), 5)
        self.assertEqual(deep_get(self.DATA, "a.b"), {"c": 1})
        self.assertEqual(deep_get(self.DATA, "a.list"), [1, 2])

    def test_missing_gives_default(self):
        self.assertIsNone(deep_get(self.DATA, "a.z"))
        self.assertEqual(deep_get(self.DATA, "a.z.q", "dflt"), "dflt")
        self.assertEqual(deep_get(self.DATA, "x.y", "dflt"), "dflt")  # x — не словарь
        self.assertEqual(deep_get(self.DATA, "a.list.0", "dflt"), "dflt")

    def test_stored_none_is_found(self):
        self.assertIsNone(deep_get(self.DATA, "none", "dflt"))

    def test_empty_path(self):
        self.assertIs(deep_get(self.DATA, ""), self.DATA)


if __name__ == "__main__":
    unittest.main()
