import unittest

from . import validate

SCHEMA = {
    "name": {"type": str, "required": True, "min": 1, "max": 5},
    "age": {"type": int, "min": 0, "max": 150},
    "role": {"type": str, "choices": ["admin", "user"]},
    "tags": {"type": list, "items": {"type": str, "min": 2}},
    "address": {"type": dict, "schema": {"city": {"type": str, "required": True}}},
    "score": {"type": float},
    "active": {"type": bool},
}


class ValidateTests(unittest.TestCase):
    def test_valid(self):
        data = {"name": "Ann", "age": 30, "role": "admin", "tags": ["ab"], "address": {"city": "X"},
                "score": 1, "active": True}
        self.assertEqual(validate(data, SCHEMA), [])

    def test_required_and_unknown(self):
        self.assertEqual(validate({"zzz": 1}, SCHEMA), ["name: required", "zzz: unknown field"])

    def test_not_a_dict(self):
        self.assertEqual(validate([], SCHEMA), ["$: expected dict"])

    def test_bool_is_not_int(self):
        self.assertEqual(validate({"name": "a", "age": True}, SCHEMA), ["age: expected int"])
        self.assertEqual(validate({"name": "a", "score": True}, SCHEMA), ["score: expected float"])

    def test_int_is_ok_for_float_but_not_vice_versa(self):
        self.assertEqual(validate({"name": "a", "score": 3}, SCHEMA), [])
        self.assertEqual(validate({"name": "a", "age": 3.5}, SCHEMA), ["age: expected int"])

    def test_bounds(self):
        self.assertEqual(validate({"name": "a", "age": -1}, SCHEMA), ["age: must be >= 0"])
        self.assertEqual(validate({"name": "a", "age": 151}, SCHEMA), ["age: must be <= 150"])
        self.assertEqual(validate({"name": "toolong"}, SCHEMA), ["name: must be <= 5"])
        self.assertEqual(validate({"name": ""}, SCHEMA), ["name: must be >= 1"])

    def test_choices(self):
        self.assertEqual(validate({"name": "a", "role": "root"}, SCHEMA), ["role: must be one of ['admin', 'user']"])

    def test_nested_and_list_paths(self):
        data = {"name": "a", "tags": ["ok", "x", 5], "address": {}}
        self.assertEqual(
            validate(data, SCHEMA),
            ["tags[1]: must be >= 2", "tags[2]: expected str", "address.city: required"],
        )

    def test_collects_all_errors_in_schema_order(self):
        data = {"age": "x", "name": 5, "extra": 1}
        self.assertEqual(validate(data, SCHEMA), ["name: expected str", "age: expected int", "extra: unknown field"])

    def test_optional_missing_is_fine(self):
        self.assertEqual(validate({"name": "a"}, SCHEMA), [])
