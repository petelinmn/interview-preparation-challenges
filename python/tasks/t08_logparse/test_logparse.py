import dataclasses
import unittest
from datetime import datetime

from . import LogEntry, errors_between, parse_line, summarize

LINE = "2024-05-01T12:30:05 ERROR [payments] Card declined (code=402)"


class ParseLineTests(unittest.TestCase):
    def test_parses_all_fields(self):
        entry = parse_line(LINE)
        self.assertEqual(entry, LogEntry(datetime(2024, 5, 1, 12, 30, 5), "ERROR", "payments", "Card declined (code=402)"))

    def test_level_is_uppercased_and_message_trimmed(self):
        entry = parse_line("2024-05-01T00:00:00 info [api]   hello world  ")
        self.assertEqual((entry.level, entry.message), ("INFO", "hello world"))

    def test_invalid_lines(self):
        for line in ["", "garbage", "2024-13-01T00:00:00 INFO [a] x", "2024-05-01T00:00:00 INFO a x",
                     "2024-05-01T00:00:00 INFO [] x", "2024-05-01T00:00:00 [a] x"]:
            with self.subTest(line=line):
                self.assertIsNone(parse_line(line))

    def test_entry_is_frozen(self):
        with self.assertRaises(dataclasses.FrozenInstanceError):
            parse_line(LINE).level = "INFO"


class SummarizeTests(unittest.TestCase):
    def test_summary(self):
        lines = [
            "2024-05-01T10:00:00 ERROR [b] x",
            "2024-05-01T10:00:01 ERROR [a] x",
            "2024-05-01T10:00:02 ERROR [b] x",
            "2024-05-01T10:00:03 WARN [a] x",
            "",
            "   ",
            "broken line",
        ]
        result = summarize(lines)
        self.assertEqual(result["total"], 4)
        self.assertEqual(result["invalid"], 1)
        self.assertEqual(result["by_level"], {"ERROR": 3, "WARN": 1})
        self.assertEqual(result["top_components"], [("b", 2), ("a", 1)])

    def test_top_components_limited_and_tie_broken_by_name(self):
        lines = [f"2024-05-01T10:00:00 ERROR [{c}] x" for c in "dcba"]
        self.assertEqual([c for c, _ in summarize(lines)["top_components"]], ["a", "b", "c"])

    def test_empty(self):
        self.assertEqual(summarize([]), {"total": 0, "invalid": 0, "by_level": {}, "top_components": []})


class ErrorsBetweenTests(unittest.TestCase):
    def test_filters_and_sorts(self):
        entries = [parse_line(f"2024-05-01T10:00:0{s} {lvl} [a] m{s}") for s, lvl in
                   [(5, "ERROR"), (1, "ERROR"), (3, "INFO"), (9, "ERROR"), (7, "ERROR")]]
        result = errors_between(entries, datetime(2024, 5, 1, 10, 0, 1), datetime(2024, 5, 1, 10, 0, 9))
        self.assertEqual([e.message for e in result], ["m1", "m5", "m7"])

    def test_end_is_exclusive_start_inclusive(self):
        e = parse_line("2024-05-01T10:00:00 ERROR [a] x")
        self.assertEqual(errors_between([e], e.time, e.time), [])
        self.assertEqual(errors_between([e], e.time, datetime(2025, 1, 1)), [e])
