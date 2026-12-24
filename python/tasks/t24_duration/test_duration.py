import unittest

from . import format_duration, humanize, parse_duration


class ParseTests(unittest.TestCase):
    def test_valid(self):
        cases = {"90s": 90, "1h30m": 5400, "1h 30m": 5400, "2d4h": 187200, "1w": 604800,
                 "1H30M": 5400, "  5m  ": 300, "30m1h": 5400, "0s": 0, "1w 1d 1h 1m 1s": 694861}
        for text, expected in cases.items():
            with self.subTest(text=text):
                self.assertEqual(parse_duration(text), expected)

    def test_invalid(self):
        for text in ["", "   ", "90", "abc", "1h garbage", "-5m", "1.5h", "1h 2h", "h", "1x", "1h,30m"]:
            with self.subTest(text=text):
                with self.assertRaises(ValueError):
                    parse_duration(text)


class FormatTests(unittest.TestCase):
    def test_format(self):
        self.assertEqual(format_duration(5405), "1h 30m 5s")
        self.assertEqual(format_duration(0), "0s")
        self.assertEqual(format_duration(60), "1m")
        self.assertEqual(format_duration(8 * 86400), "1w 1d")

    def test_max_parts(self):
        self.assertEqual(format_duration(2 * 86400 + 4 * 3600 + 30 * 60, max_parts=2), "2d 4h")
        self.assertEqual(format_duration(30, max_parts=3), "30s")

    def test_negative(self):
        with self.assertRaises(ValueError):
            format_duration(-1)

    def test_round_trip(self):
        for seconds in [0, 1, 59, 60, 3661, 90061, 1234567]:
            self.assertEqual(parse_duration(format_duration(seconds)), seconds)


class HumanizeTests(unittest.TestCase):
    def test_humanize(self):
        cases = {0: "just now", 4: "just now", 5: "5 seconds ago", 42: "42 seconds ago", 60: "1 minute ago",
                 119: "1 minute ago", 300: "5 minutes ago", 3600: "1 hour ago", 10800: "3 hours ago",
                 86400: "1 day ago", 172800: "2 days ago", 86399: "23 hours ago"}
        for seconds, expected in cases.items():
            with self.subTest(seconds=seconds):
                self.assertEqual(humanize(seconds), expected)
