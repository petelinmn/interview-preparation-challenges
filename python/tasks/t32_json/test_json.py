import enum
import json
import pathlib
import unittest
from dataclasses import dataclass
from datetime import date, datetime, timezone
from decimal import Decimal

from . import Event, dumps, loads_event


class Color(enum.Enum):
    RED = "red"


@dataclass
class Inner:
    when: date
    price: Decimal


@dataclass
class Outer:
    name: str
    inner: Inner
    tags: set


class DumpsTests(unittest.TestCase):
    def test_plain_json_is_unchanged_and_sorted(self):
        self.assertEqual(dumps({"b": 1, "a": [1, 2, None, True]}), '{"a": [1, 2, null, true], "b": 1}')

    def test_special_types(self):
        self.assertEqual(dumps(datetime(2024, 5, 1, 12, 30)), '"2024-05-01T12:30:00"')
        self.assertEqual(dumps(date(2024, 5, 1)), '"2024-05-01"')
        self.assertEqual(dumps(Decimal("10.50")), '"10.50"')
        self.assertEqual(dumps({3, 1, 2}), "[1, 2, 3]")
        self.assertEqual(dumps(frozenset({"b", "a"})), '["a", "b"]')
        self.assertEqual(dumps(Color.RED), '"red"')
        self.assertEqual(dumps(b"hi"), '"aGk="')
        self.assertEqual(dumps(pathlib.PurePosixPath("/a/b")), '"/a/b"')

    def test_mixed_set_does_not_crash(self):
        self.assertCountEqual(json.loads(dumps({1, "a"})), [1, "a"])

    def test_nested_dataclasses(self):
        obj = Outer("x", Inner(date(2024, 1, 2), Decimal("1.5")), {"b", "a"})
        self.assertEqual(
            json.loads(dumps(obj)),
            {"name": "x", "inner": {"when": "2024-01-02", "price": "1.5"}, "tags": ["a", "b"]},
        )

    def test_to_json_protocol(self):
        class Money:
            def to_json(self):
                return {"amount": "5", "cur": "USD"}

        self.assertEqual(json.loads(dumps([Money()])), [{"amount": "5", "cur": "USD"}])

    def test_unsupported_type(self):
        with self.assertRaisesRegex(TypeError, "complex"):
            dumps(1j)

    def test_unicode_kept_and_kwargs_forwarded(self):
        self.assertEqual(dumps({"k": "привет"}), '{"k": "привет"}')
        self.assertIn("\n", dumps({"a": 1}, indent=2))

    def test_circular_reference(self):
        data = []
        data.append(data)
        with self.assertRaises(ValueError):
            dumps(data)


class LoadsEventTests(unittest.TestCase):
    def test_full_event(self):
        event = loads_event('{"type": "buy", "at": "2024-05-01T10:00:00+00:00", "amount": "12.30", "tags": ["a", "b"], "x": 1}')
        self.assertEqual(event, Event("buy", datetime(2024, 5, 1, 10, tzinfo=timezone.utc), Decimal("12.30"), ("a", "b")))

    def test_defaults(self):
        event = loads_event('{"type": "t", "at": "2024-05-01T10:00:00"}')
        self.assertEqual((event.amount, event.tags), (Decimal("0"), ()))

    def test_errors(self):
        for text, fragment in [
            ('{"at": "2024-05-01T10:00:00"}', "type"),
            ('{"type": "t"}', "at"),
            ("not json", "json"),
            ('{"type": "t", "at": "yesterday"}', "invalid"),
            ('{"type": "t", "at": "2024-05-01T10:00:00", "amount": "abc"}', "invalid"),
            ("[1, 2]", "object"),
        ]:
            with self.subTest(text=text):
                with self.assertRaisesRegex(ValueError, fragment):
                    loads_event(text)

    def test_round_trip(self):
        event = Event("sale", datetime(2024, 5, 1, 10, 5), Decimal("99.99"), ("x", "y"))
        self.assertEqual(loads_event(dumps(event)), event)
