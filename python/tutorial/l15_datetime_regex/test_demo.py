"""Примеры к уроку 15. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l15_datetime_regex.test_demo -v
"""
import calendar
import re
import unittest
from datetime import date, datetime, time, timedelta, timezone


class Demo(unittest.TestCase):
    def test_dates_and_timedelta(self):
        d = date(2024, 2, 28)
        self.assertEqual(d + timedelta(days=2), date(2024, 3, 1))  # 2024 — високосный
        self.assertEqual((date(2024, 3, 1) - date(2024, 1, 1)).days, 60)
        self.assertEqual(d.weekday(), 2)  # среда: понедельник = 0
        self.assertEqual(d.isoweekday(), 3)
        self.assertEqual(d.replace(day=1), date(2024, 2, 1))
        self.assertTrue(calendar.isleap(2024) and not calendar.isleap(1900))
        self.assertEqual(calendar.monthrange(2024, 2), (3, 29))  # (день недели 1-го числа, дней в месяце)
        delta = timedelta(hours=1, minutes=30)
        self.assertEqual(delta.total_seconds(), 5400)
        self.assertEqual(timedelta(days=1, seconds=1).days, 1)

    def test_parsing_and_formatting(self):
        self.assertEqual(date.fromisoformat("2024-05-01"), date(2024, 5, 1))
        dt = datetime.strptime("01.05.2024 13:45", "%d.%m.%Y %H:%M")
        self.assertEqual(dt, datetime(2024, 5, 1, 13, 45))
        self.assertEqual(dt.strftime("%Y/%m/%d %H:%M"), "2024/05/01 13:45")
        self.assertEqual(dt.isoformat(), "2024-05-01T13:45:00")
        self.assertEqual(datetime.fromisoformat("2024-05-01T13:45:00"), dt)
        with self.assertRaises(ValueError):
            date.fromisoformat("2024-02-30")  # такого дня нет
        with self.assertRaises(ValueError):
            datetime.strptime("2024-13-01", "%Y-%m-%d")

    def test_fromisoformat_is_lenient(self):
        self.assertEqual(date.fromisoformat("20240501"), date(2024, 5, 1))  # compact-форма тоже принимается
        self.assertEqual(date.fromisoformat("2024-W01-1"), date(2024, 1, 1))  # ISO-неделя
        self.assertIsNone(re.fullmatch(r"\d{4}-\d{2}-\d{2}", "20240501"))  # поэтому строгая проверка отдельно

    def test_aware_vs_naive(self):
        naive = datetime(2024, 5, 1, 12, 0)
        aware = datetime(2024, 5, 1, 12, 0, tzinfo=timezone.utc)
        with self.assertRaises(TypeError):
            naive - aware  # смешивать нельзя
        msk = timezone(timedelta(hours=3))
        local = aware.astimezone(msk)
        self.assertEqual(local.hour, 15)
        self.assertEqual(local, aware)  # тот же момент времени
        self.assertEqual(aware.isoformat(), "2024-05-01T12:00:00+00:00")
        self.assertEqual(aware.timestamp(), 1714564800.0)

    def test_now_is_passed_in(self):
        def is_expired(deadline, now):
            return now > deadline

        self.assertTrue(is_expired(datetime(2024, 1, 1), now=datetime(2024, 1, 2)))  # тест не зависит от часов

    def test_time_and_combine(self):
        t = time(9, 30)
        self.assertEqual(datetime.combine(date(2024, 5, 1), t), datetime(2024, 5, 1, 9, 30))
        self.assertEqual((datetime(2024, 5, 1, 9, 30) + timedelta(hours=20)).day, 2)

    def test_regex_basics(self):
        self.assertIsNotNone(re.search(r"\d+", "abc 123"))
        self.assertIsNone(re.match(r"\d+", "abc 123"))  # match — только с начала
        self.assertIsNone(re.fullmatch(r"\d+", "123abc"))
        self.assertEqual(re.findall(r"\d+", "a1 b22 c333"), ["1", "22", "333"])
        self.assertEqual(re.sub(r"\s+", " ", "a   b \n c"), "a b c")
        self.assertEqual(re.split(r"[,;]\s*", "a, b;c"), ["a", "b", "c"])
        m = re.search(r"(\d+)-(\d+)", "range 10-20")
        self.assertEqual((m.group(0), m.group(1), m.groups(), m.span()), ("10-20", "10", ("10", "20"), (6, 11)))

    def test_named_groups_and_functions_in_sub(self):
        m = re.fullmatch(r"(?P<key>\w+)=(?P<value>.*)", "name=Ann")
        self.assertEqual(m.groupdict(), {"key": "name", "value": "Ann"})
        self.assertEqual(re.sub(r"\d+", lambda m: str(int(m.group()) * 2), "a1 b20"), "a2 b40")
        self.assertEqual(re.sub(r"(\w+)@(\w+)", r"\2 at \1", "bob@site"), "site at bob")
        self.assertEqual([m.start() for m in re.finditer("a", "banana")], [1, 3, 5])

    def test_greedy_and_flags(self):
        self.assertEqual(re.findall(r"<.+>", "<a><b>"), ["<a><b>"])  # жадно
        self.assertEqual(re.findall(r"<.+?>", "<a><b>"), ["<a>", "<b>"])  # лениво
        self.assertTrue(re.search("hello", "HELLO", re.IGNORECASE))
        self.assertEqual(re.findall(r"^\w+", "a b\nc d", re.MULTILINE), ["a", "c"])
        self.assertEqual(re.escape("a.b*c"), r"a\.b\*c")
        self.assertEqual(re.findall(re.escape("1+1"), "1+1=2"), ["1+1"])
        pattern = re.compile(r"(?P<h>\d{2}):(?P<m>\d{2})")
        self.assertEqual(pattern.search("at 09:05").group("m"), "05")


if __name__ == "__main__":
    unittest.main()
