import unittest

from . import Scheduler


class Clock:
    def __init__(self):
        self.now = 0

    def __call__(self):
        return self.now


class SchedulerTests(unittest.TestCase):
    def setUp(self):
        self.clock = Clock()
        self.s = Scheduler(self.clock)

    def test_due_returns_only_ready_tasks_in_order(self):
        self.s.schedule("late", 10)
        self.s.schedule("early", 2)
        self.s.schedule("mid", 5)
        self.assertEqual(self.s.due(), [])
        self.clock.now = 6
        self.assertEqual(self.s.due(), ["early", "mid"])
        self.assertEqual(len(self.s), 1)
        self.clock.now = 100
        self.assertEqual(self.s.due(), ["late"])
        self.assertEqual(self.s.due(), [])

    def test_priority_then_insertion_order_for_equal_times(self):
        self.s.schedule("a", 1, priority=0)
        self.s.schedule("b", 1, priority=5)
        self.s.schedule("c", 1, priority=0)
        self.s.schedule("d", 1, priority=5)
        self.clock.now = 1
        self.assertEqual(self.s.due(), ["b", "d", "a", "c"])

    def test_ids_are_sequential(self):
        self.assertEqual([self.s.schedule("x", 1) for _ in range(3)], [1, 2, 3])

    def test_cancel(self):
        keep = self.s.schedule("keep", 1)
        drop = self.s.schedule("drop", 1)
        self.assertTrue(self.s.cancel(drop))
        self.assertFalse(self.s.cancel(drop))
        self.assertFalse(self.s.cancel(999))
        self.assertEqual(len(self.s), 1)
        self.clock.now = 5
        self.assertEqual(self.s.due(), ["keep"])
        self.assertFalse(self.s.cancel(keep))

    def test_next_run_at_skips_cancelled(self):
        self.assertIsNone(self.s.next_run_at())
        first = self.s.schedule("a", 3)
        self.s.schedule("b", 7)
        self.assertEqual(self.s.next_run_at(), 3)
        self.s.cancel(first)
        self.assertEqual(self.s.next_run_at(), 7)

    def test_reschedule(self):
        task = self.s.schedule("a", 5)
        self.assertTrue(self.s.reschedule(task, 20))
        self.clock.now = 10
        self.assertEqual(self.s.due(), [])
        self.assertEqual(self.s.next_run_at(), 20)
        self.assertTrue(self.s.reschedule(task, 1))
        self.assertEqual(self.s.due(), ["a"])
        self.assertFalse(self.s.reschedule(task, 5))
        self.assertEqual(len(self.s), 0)

    def test_every_runs_from_scheduled_time_without_drift(self):
        self.s.every("tick", 10, first_run_at=10)
        self.clock.now = 10
        self.assertEqual(self.s.due(), ["tick"])
        self.clock.now = 27
        self.assertEqual(self.s.due(), ["tick"])
        self.assertEqual(self.s.next_run_at(), 30)
        self.clock.now = 55
        self.assertEqual(self.s.due(), ["tick", "tick", "tick"])
        self.assertEqual(self.s.next_run_at(), 60)

    def test_every_default_first_run_and_cancel(self):
        self.clock.now = 100
        task = self.s.every("job", 5)
        self.assertEqual(self.s.next_run_at(), 105)
        self.assertTrue(self.s.cancel(task))
        self.clock.now = 500
        self.assertEqual(self.s.due(), [])

    def test_every_is_bounded_per_call(self):
        self.s.every("spam", 1, first_run_at=1)
        self.clock.now = 10_000
        result = self.s.due()
        self.assertLessEqual(len(result), 100)
        self.assertGreaterEqual(len(result), 1)
        self.assertGreater(self.s.next_run_at(), 10_000)

    def test_every_validation(self):
        with self.assertRaises(ValueError):
            self.s.every("bad", 0)

    def test_many_cancelled_tasks_do_not_break_ordering(self):
        ids = [self.s.schedule(f"t{i}", i) for i in range(1000)]
        for task in ids[::2]:
            self.s.cancel(task)
        self.clock.now = 2000
        self.assertEqual(self.s.due(), [f"t{i}" for i in range(1, 1000, 2)])
        self.assertEqual(len(self.s), 0)
