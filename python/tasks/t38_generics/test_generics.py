import typing
import unittest
from dataclasses import dataclass

try:
    from . import (Closeable, InMemoryRepository, NotFoundError, Repository, close_all, first,
                   group_by)
except ImportError:  # заготовка: решение добавляет эти имена
    from . import NotFoundError, Repository
    InMemoryRepository = Closeable = close_all = first = group_by = None


@dataclass
class User:
    id: int
    name: str
    age: int = 0


class RepositoryTests(unittest.TestCase):
    def setUp(self):
        self.repo = InMemoryRepository()
        self.repo.add(User(1, "ann", 30))
        self.repo.add(User(2, "bob", 20))
        self.repo.add(User(3, "cat", 30))

    def test_add_get_contains_len(self):
        self.assertEqual(len(self.repo), 3)
        self.assertEqual(self.repo.get(2).name, "bob")
        self.assertIsNone(self.repo.get(99))
        self.assertIn(1, self.repo)
        self.assertNotIn(99, self.repo)

    def test_add_returns_item_and_rejects_duplicates(self):
        user = User(10, "x")
        self.assertIs(self.repo.add(user), user)
        with self.assertRaises(ValueError):
            self.repo.add(User(10, "y"))

    def test_get_or_raise(self):
        self.assertEqual(self.repo.get_or_raise(1).name, "ann")
        with self.assertRaises(NotFoundError) as ctx:
            self.repo.get_or_raise(99)
        self.assertIsInstance(ctx.exception, LookupError)

    def test_update_and_delete(self):
        self.repo.update(User(2, "bobby", 21))
        self.assertEqual(self.repo.get(2).name, "bobby")
        with self.assertRaises(NotFoundError):
            self.repo.update(User(99, "none"))
        self.assertTrue(self.repo.delete(2))
        self.assertFalse(self.repo.delete(2))
        self.assertEqual(len(self.repo), 2)

    def test_find_and_iteration_keep_insertion_order(self):
        self.assertEqual([u.name for u in self.repo.find(lambda u: u.age == 30)], ["ann", "cat"])
        self.assertEqual([u.id for u in self.repo], [1, 2, 3])

    def test_iteration_survives_deletion_during_loop(self):
        for user in self.repo:
            self.repo.delete(user.id)
        self.assertEqual(len(self.repo), 0)

    def test_repository_is_abstract(self):
        with self.assertRaises(TypeError):
            Repository()
        self.assertTrue(issubclass(InMemoryRepository, Repository))

    def test_type_hints_are_present(self):
        hints = typing.get_type_hints(InMemoryRepository.find)
        self.assertIn("predicate", hints)
        self.assertIn("return", hints)
        self.assertIn("id", typing.get_type_hints(InMemoryRepository.get))


class HelpersTests(unittest.TestCase):
    def test_group_by_keeps_first_seen_order(self):
        users = [User(1, "a", 30), User(2, "b", 20), User(3, "c", 30)]
        groups = group_by(users, lambda u: u.age)
        self.assertEqual(list(groups), [30, 20])
        self.assertEqual([u.id for u in groups[30]], [1, 3])
        self.assertEqual(group_by([], lambda u: u), {})

    def test_first(self):
        self.assertEqual(first([5, 6]), 5)
        self.assertIsNone(first([]))
        self.assertEqual(first(iter([]), "dflt"), "dflt")
        self.assertEqual(first(x for x in range(3) if x > 0), 1)

    def test_close_all(self):
        closed = []

        class Res:
            def __init__(self, name):
                self.name = name

            def close(self):
                closed.append(self.name)

        left = close_all(Res("a"), "not closeable", Res("b"), 42)
        self.assertEqual(closed, ["a", "b"])
        self.assertEqual(left, ["not closeable", 42])
        self.assertTrue(isinstance(Res("x"), Closeable))
        self.assertFalse(isinstance("str", Closeable))

    def test_close_all_collects_errors_but_closes_everything(self):
        closed = []

        class Bad:
            def close(self):
                raise OSError("bad")

        class Good:
            def close(self):
                closed.append("good")

        with self.assertRaises(ExceptionGroup) as ctx:
            close_all(Bad(), Good(), Bad())
        self.assertEqual(closed, ["good"])
        self.assertEqual(len(ctx.exception.exceptions), 2)
