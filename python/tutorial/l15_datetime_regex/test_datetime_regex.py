import unittest
from datetime import date

from . import (
    add_workdays,
    age_on,
    days_between,
    extract_emails,
    format_duration,
    normalize_phone,
    parse_date,
    parse_log_line,
)


class ParseDateTests(unittest.TestCase):
    def test_valid(self):
        self.assertEqual(parse_date("2024-05-01"), date(2024, 5, 1))
        self.assertEqual(parse_date("2024-02-29"), date(2024, 2, 29))

    def test_invalid(self):
        for bad in ["", "2024-02-30", "2023-02-29", "20240501", "2024-5-1", " 2024-05-01", "2024-05-01 ", "2024-13-01", "abc", "2024-W01-1", "2024-05-01T10:00"]:
            with self.subTest(text=bad):
                self.assertIsNone(parse_date(bad))


class DaysBetweenTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(days_between("2024-01-01", "2024-03-01"), 60)
        self.assertEqual(days_between("2024-03-01", "2024-01-01"), -60)
        self.assertEqual(days_between("2024-05-01", "2024-05-01"), 0)
        self.assertEqual(days_between("2023-12-31", "2024-01-01"), 1)

    def test_invalid(self):
        with self.assertRaises(ValueError):
            days_between("nope", "2024-01-01")
        with self.assertRaises(ValueError):
            days_between("2024-01-01", "20240101")


class AgeOnTests(unittest.TestCase):
    def test_cases(self):
        birth = date(1990, 6, 15)
        self.assertEqual(age_on(birth, date(2024, 6, 14)), 33)
        self.assertEqual(age_on(birth, date(2024, 6, 15)), 34)
        self.assertEqual(age_on(birth, date(2024, 12, 31)), 34)
        self.assertEqual(age_on(birth, birth), 0)

    def test_leap_day_birthday(self):
        birth = date(2000, 2, 29)
        self.assertEqual(age_on(birth, date(2023, 2, 28)), 22)
        self.assertEqual(age_on(birth, date(2023, 3, 1)), 23)
        self.assertEqual(age_on(birth, date(2024, 2, 29)), 24)

    def test_future_birth(self):
        with self.assertRaises(ValueError):
            age_on(date(2030, 1, 1), date(2024, 1, 1))


class AddWorkdaysTests(unittest.TestCase):
    def test_cases(self):
        friday = date(2024, 5, 3)
        self.assertEqual(add_workdays(friday, 1), date(2024, 5, 6))  # пятница + 1 = понедельник
        self.assertEqual(add_workdays(date(2024, 5, 1), 3), date(2024, 5, 6))  # среда + 3
        self.assertEqual(add_workdays(friday, 5), date(2024, 5, 10))
        self.assertEqual(add_workdays(date(2024, 5, 4), 1), date(2024, 5, 6))  # суббота + 1

    def test_zero_and_negative(self):
        saturday = date(2024, 5, 4)
        self.assertEqual(add_workdays(saturday, 0), saturday)
        with self.assertRaises(ValueError):
            add_workdays(saturday, -1)

    def test_long_span(self):
        self.assertEqual(add_workdays(date(2024, 1, 1), 260), date(2024, 12, 30))  # 52 недели


class FormatDurationTests(unittest.TestCase):
    def test_cases(self):
        cases = [(3725, "1h 02m 05s"), (125, "2m 05s"), (5, "5s"), (0, "0s"), (3600, "1h 00m 00s"), (60, "1m 00s"), (59, "59s"), (86400, "24h 00m 00s"), (360000, "100h 00m 00s")]
        for seconds, want in cases:
            with self.subTest(seconds=seconds):
                self.assertEqual(format_duration(seconds), want)

    def test_negative(self):
        with self.assertRaises(ValueError):
            format_duration(-1)


class ExtractEmailsTests(unittest.TestCase):
    def test_cases(self):
        text = "Write to a.b+c@mail.example.com, or bob@site.org. Not: @nobody, x@y, plain.text"
        self.assertEqual(extract_emails(text), ["a.b+c@mail.example.com", "bob@site.org"])

    def test_order_and_duplicates(self):
        self.assertEqual(extract_emails("b@x.io a@x.io b@x.io"), ["b@x.io", "a@x.io", "b@x.io"])

    def test_none(self):
        self.assertEqual(extract_emails(""), [])
        self.assertEqual(extract_emails("no emails here @ all"), [])

    def test_trailing_punctuation(self):
        self.assertEqual(extract_emails("(mail me: a@b.com)"), ["a@b.com"])
        self.assertEqual(extract_emails("a@b.com."), ["a@b.com"])


class ParseLogLineTests(unittest.TestCase):
    def test_valid(self):
        got = parse_log_line("2024-05-01 12:30:45 ERROR [auth] Login failed: bob")
        self.assertEqual(
            got,
            {"date": "2024-05-01", "time": "12:30:45", "level": "ERROR", "component": "auth", "message": "Login failed: bob"},
        )

    def test_message_may_contain_brackets_and_spaces(self):
        got = parse_log_line("2024-05-01 00:00:00 INFO [db] pool [size=5]  ready")
        self.assertEqual(got["message"], "pool [size=5]  ready")
        self.assertEqual(got["component"], "db")

    def test_invalid(self):
        for bad in [
            "",
            "garbage",
            "2024-05-01 12:30:45 FATAL [auth] boom",  # неизвестный уровень
            "2024-05-01 12:30:45 INFO auth no brackets",
            "2024-05-01 12:30:45 INFO [auth] ",  # пустое сообщение
            "2024-05-01 12:30 INFO [auth] short time",
            " 2024-05-01 12:30:45 INFO [auth] leading space",
        ]:
            with self.subTest(line=bad):
                self.assertIsNone(parse_log_line(bad))

    def test_all_levels(self):
        for level in ("DEBUG", "INFO", "WARNING", "ERROR"):
            with self.subTest(level=level):
                self.assertEqual(parse_log_line(f"2024-01-01 01:02:03 {level} [x] m")["level"], level)


class NormalizePhoneTests(unittest.TestCase):
    def test_valid(self):
        cases = [
            ("8 (912) 345-67-89", "+79123456789"),
            ("+7 912 345 67 89", "+79123456789"),
            ("79123456789", "+79123456789"),
            ("912-345-67-89", "+79123456789"),
            ("9123456789", "+79123456789"),
        ]
        for text, want in cases:
            with self.subTest(text=text):
                self.assertEqual(normalize_phone(text), want)

    def test_invalid(self):
        for bad in ["", "123", "+1 555 123 4567", "9123456", "891234567890", "abc", "69123456789"]:
            with self.subTest(text=bad):
                self.assertIsNone(normalize_phone(bad))


if __name__ == "__main__":
    unittest.main()
