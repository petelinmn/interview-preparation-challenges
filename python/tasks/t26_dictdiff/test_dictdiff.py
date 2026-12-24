import unittest

from . import apply_diff, deep_merge, diff, get_path, set_path


class MergeTests(unittest.TestCase):
    def test_nested_merge_and_replace(self):
        base = {"db": {"host": "a", "port": 1}, "tags": [1, 2], "debug": False}
        override = {"db": {"host": "b"}, "tags": [3]}
        self.assertEqual(
            deep_merge(base, override),
            {"db": {"host": "b", "port": 1}, "tags": [3], "debug": False},
        )

    def test_none_deletes_key(self):
        self.assertEqual(deep_merge({"a": 1, "b": {"c": 2, "d": 3}}, {"a": None, "b": {"c": None}}), {"b": {"d": 3}})
        self.assertEqual(deep_merge({}, {"x": None}), {})

    def test_type_change_replaces(self):
        self.assertEqual(deep_merge({"a": {"b": 1}}, {"a": 5}), {"a": 5})
        self.assertEqual(deep_merge({"a": 5}, {"a": {"b": 1}}), {"a": {"b": 1}})

    def test_inputs_are_not_mutated_or_shared(self):
        base = {"a": {"b": [1]}}
        override = {"c": {"d": [2]}}
        result = deep_merge(base, override)
        result["a"]["b"].append(99)
        result["c"]["d"].append(99)
        self.assertEqual(base, {"a": {"b": [1]}})
        self.assertEqual(override, {"c": {"d": [2]}})


class DiffTests(unittest.TestCase):
    def test_basic(self):
        old = {"a": 1, "b": {"c": 2, "d": 3}, "gone": True}
        new = {"a": 1, "b": {"c": 5, "e": 9}, "new": [1]}
        result = diff(old, new)
        self.assertEqual(result["added"], {"b.e": 9, "new": [1]})
        self.assertEqual(result["removed"], {"b.d": 3, "gone": True})
        self.assertEqual(result["changed"], {"b.c": (2, 5)})

    def test_identical(self):
        self.assertEqual(diff({"a": {"b": 1}}, {"a": {"b": 1}}), {"added": {}, "removed": {}, "changed": {}})

    def test_dict_to_scalar_is_a_change_on_the_key(self):
        result = diff({"a": {"b": 1}}, {"a": 5})
        self.assertEqual(result["changed"], {"a": ({"b": 1}, 5)})
        self.assertEqual(result["removed"], {})

    def test_bool_and_int_are_different(self):
        self.assertEqual(diff({"a": 1}, {"a": True})["changed"], {"a": (1, True)})

    def test_lists_compared_whole(self):
        self.assertEqual(diff({"a": [1, 2]}, {"a": [1, 3]})["changed"], {"a": ([1, 2], [1, 3])})

    def test_apply_round_trip(self):
        old = {"a": 1, "b": {"c": 2, "d": {"x": 1}}, "gone": 1}
        new = {"a": 2, "b": {"c": 2, "e": [1]}, "n": {"m": 1}}
        self.assertEqual(apply_diff(old, diff(old, new)), new)
        self.assertEqual(old["a"], 1)


class PathTests(unittest.TestCase):
    def test_get_path(self):
        d = {"a": {"b": {"c": 7}}, "x": 1}
        self.assertEqual(get_path(d, "a.b.c"), 7)
        self.assertEqual(get_path(d, "a.b"), {"c": 7})
        self.assertIsNone(get_path(d, "a.z.c"))
        self.assertEqual(get_path(d, "x.y", "dflt"), "dflt")

    def test_get_path_returns_stored_none_not_default(self):
        self.assertIsNone(get_path({"a": None}, "a", "dflt"))

    def test_set_path_creates_parents(self):
        d = {}
        set_path(d, "a.b.c", 1)
        set_path(d, "a.b.d", 2)
        self.assertEqual(d, {"a": {"b": {"c": 1, "d": 2}}})

    def test_set_path_through_scalar(self):
        with self.assertRaises(TypeError):
            set_path({"a": 1}, "a.b", 2)
