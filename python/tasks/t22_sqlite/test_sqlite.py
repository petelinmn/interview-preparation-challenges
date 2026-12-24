import unittest
from datetime import datetime, timezone

from . import TaskRepository

NOW = datetime(2024, 5, 1, 12, 0, tzinfo=timezone.utc)


class RepositoryTests(unittest.TestCase):
    def setUp(self):
        self.repo = TaskRepository(clock=lambda: NOW)
        self.addCleanup(self.repo.close)

    def test_add_and_get(self):
        task_id = self.repo.add("write tests", priority=2)
        task = self.repo.get(task_id)
        self.assertEqual((task["title"], task["done"], task["priority"]), ("write tests", 0, 2))
        self.assertEqual(task["created_at"], NOW.isoformat())

    def test_get_missing(self):
        self.assertIsNone(self.repo.get(999))

    def test_empty_title_is_rejected_without_side_effects(self):
        for bad in ["", "   ", None]:
            with self.assertRaises(ValueError):
                self.repo.add(bad)
        self.assertEqual(self.repo.list(), [])
        self.assertEqual(self.repo.add("ok"), 1)

    def test_complete(self):
        task_id = self.repo.add("a")
        self.assertTrue(self.repo.complete(task_id))
        self.assertEqual(self.repo.get(task_id)["done"], 1)
        self.assertFalse(self.repo.complete(12345))

    def test_list_order_and_filters(self):
        a = self.repo.add("a", priority=1)
        b = self.repo.add("b", priority=5)
        c = self.repo.add("c", priority=5)
        self.repo.complete(b)
        self.assertEqual([t["id"] for t in self.repo.list()], [b, c, a])
        self.assertEqual([t["id"] for t in self.repo.list(done=True)], [b])
        self.assertEqual([t["id"] for t in self.repo.list(done=False)], [c, a])
        self.assertEqual([t["id"] for t in self.repo.list(limit=2)], [b, c])

    def test_add_many_is_atomic(self):
        self.repo.add_many(["x", "y"])
        with self.assertRaises(ValueError):
            self.repo.add_many(["z", "", "w"])
        self.assertEqual([t["title"] for t in self.repo.list()], ["x", "y"])

    def test_sql_injection_is_just_data(self):
        evil = "x'); DROP TABLE tasks; --"
        task_id = self.repo.add(evil)
        self.assertEqual(self.repo.get(task_id)["title"], evil)
        self.assertEqual(len(self.repo.list()), 1)
        self.repo.migrate()
        self.assertEqual(self.repo.list(tag="' OR '1'='1"), [])

    def test_migration_adds_tag_column_once(self):
        self.repo.add("before")
        self.repo.migrate()
        self.repo.migrate()
        task_id = self.repo.add("after", tag="work")
        self.assertEqual(self.repo.get(task_id)["tag"], "work")
        self.assertIsNone(self.repo.get(1)["tag"])
        self.assertEqual([t["title"] for t in self.repo.list(tag="work")], ["after"])

    def test_context_manager_closes(self):
        with TaskRepository() as repo:
            repo.add("a")
        import sqlite3

        with self.assertRaises(sqlite3.ProgrammingError):
            repo.add("b")
