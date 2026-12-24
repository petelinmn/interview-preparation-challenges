import unittest

from . import flatten, flatten_dict, unflatten_dict


class FlattenTests(unittest.TestCase):
    def test_nested(self):
        self.assertEqual(flatten([1, [2, (3, [4])], "ab"]), [1, 2, 3, 4, "ab"])

    def test_empty_and_flat(self):
        self.assertEqual(flatten([]), [])
        self.assertEqual(flatten([[], [[]]]), [])
        self.assertEqual(flatten([1, 2]), [1, 2])

    def test_strings_and_bytes_are_atoms(self):
        self.assertEqual(flatten(["abc", [b"xy"]]), ["abc", b"xy"])

    def test_very_deep_nesting(self):
        deep = [1]
        for _ in range(5000):
            deep = [deep]
        self.assertEqual(flatten(deep), [1])

    def test_preserves_order(self):
        self.assertEqual(flatten([[1, [2]], 3, [[4], 5]]), [1, 2, 3, 4, 5])


class FlattenDictTests(unittest.TestCase):
    def test_flatten(self):
        data = {"a": {"b": 1, "c": {"d": 2}}, "e": 3}
        self.assertEqual(flatten_dict(data), {"a.b": 1, "a.c.d": 2, "e": 3})

    def test_custom_separator_and_non_str_keys(self):
        self.assertEqual(flatten_dict({1: {2: "x"}}, sep="/"), {"1/2": "x"})

    def test_empty_dict_is_kept_as_a_leaf(self):
        self.assertEqual(flatten_dict({"a": {}, "b": {"c": {}}}), {"a": {}, "b.c": {}})

    def test_lists_are_leaves(self):
        self.assertEqual(flatten_dict({"a": {"b": [1, 2]}}), {"a.b": [1, 2]})

    def test_round_trip(self):
        data = {"a": {"b": 1, "c": {"d": 2}}, "e": 3}
        self.assertEqual(unflatten_dict(flatten_dict(data)), data)


class UnflattenTests(unittest.TestCase):
    def test_unflatten(self):
        self.assertEqual(unflatten_dict({"a.b": 1, "a.c": 2, "d": 3}), {"a": {"b": 1, "c": 2}, "d": 3})

    def test_conflicts(self):
        with self.assertRaises(ValueError):
            unflatten_dict({"a": 1, "a.b": 2})
        with self.assertRaises(ValueError):
            unflatten_dict({"a.b": 2, "a": 1})
