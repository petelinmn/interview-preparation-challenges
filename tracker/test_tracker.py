import contextlib
import io
import tempfile
import unittest
from datetime import date
from pathlib import Path

import tracker


def entry(item, result, day, minutes=None):
    return {"item": item, "result": result, "date": f"2026-01-{day:02}", "minutes": minutes}


class TrackerTest(unittest.TestCase):
    def test_interval_grows_after_success(self):
        log = [entry("a", "ok", 1), entry("a", "ok", 4)]
        self.assertEqual(date(2026, 1, 11), tracker.schedule(log)["a"])

    def test_fail_resets(self):
        log = [entry("a", "ok", 1), entry("a", "fail", 4)]
        self.assertEqual(date(2026, 1, 5), tracker.schedule(log)["a"])
        log.append(entry("a", "ok", 5))
        self.assertEqual(date(2026, 1, 8), tracker.schedule(log)["a"])

    def test_hard_keeps_interval(self):
        log = [entry("a", "ok", 1), entry("a", "ok", 4), entry("a", "hard", 11)]
        self.assertEqual(date(2026, 1, 18), tracker.schedule(log)["a"])

    def test_overdue_oldest_first(self):
        log = [entry("late", "ok", 1), entry("soon", "fail", 9), entry("later", "ok", 10)]
        items = [item for _, item in tracker.overdue(log, date(2026, 1, 10))]
        self.assertEqual(["late", "soon"], items)

    def test_stats_by_section(self):
        log = [entry("dotnet/1", "ok", 1, 10), entry("dotnet/2", "fail", 1)]
        self.assertEqual({"total": 2, "ok": 1, "minutes": 10}, tracker.stats(log)["dotnet"])

    def test_done_is_saved(self):
        with tempfile.TemporaryDirectory() as folder, contextlib.redirect_stdout(io.StringIO()):
            path = Path(folder) / "log.json"
            tracker.main(["done", "theory/async", "--result", "ok"], path, date(2026, 1, 1))
            self.assertEqual("theory/async", tracker.load(path)[0]["item"])


if __name__ == "__main__":
    unittest.main()
