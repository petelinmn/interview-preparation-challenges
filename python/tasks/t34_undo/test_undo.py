import unittest

from . import Editor


class EditorTests(unittest.TestCase):
    def test_insert_delete_replace(self):
        e = Editor("hello")
        e.insert(5, " world")
        e.delete(0, 1)
        e.replace(0, 4, "J")
        self.assertEqual(e.text, "J world")

    def test_bounds(self):
        e = Editor("abc")
        with self.assertRaises(IndexError):
            e.insert(4, "x")
        with self.assertRaises(IndexError):
            e.insert(-1, "x")
        with self.assertRaises(IndexError):
            e.delete(2, 5)
        with self.assertRaises(ValueError):
            e.delete(0, 0)
        self.assertEqual(e.text, "abc")
        self.assertFalse(e.can_undo)

    def test_undo_redo(self):
        e = Editor("a")
        e.insert(1, "b")
        e.insert(2, "c")
        self.assertTrue(e.undo())
        self.assertEqual(e.text, "ab")
        self.assertTrue(e.can_redo)
        self.assertTrue(e.redo())
        self.assertEqual(e.text, "abc")
        self.assertFalse(e.redo())
        e.undo()
        e.undo()
        self.assertEqual(e.text, "a")
        self.assertFalse(e.undo())

    def test_delete_is_restored(self):
        e = Editor("abcdef")
        e.delete(1, 3)
        self.assertEqual(e.text, "aef")
        e.undo()
        self.assertEqual(e.text, "abcdef")

    def test_replace_is_a_single_step(self):
        e = Editor("hello world")
        e.replace(0, 5, "bye")
        e.undo()
        self.assertEqual(e.text, "hello world")
        e.redo()
        self.assertEqual(e.text, "bye world")

    def test_new_command_clears_redo(self):
        e = Editor("")
        e.insert(0, "a")
        e.undo()
        e.insert(0, "b")
        self.assertFalse(e.can_redo)
        self.assertEqual(e.text, "b")

    def test_group_is_one_step(self):
        e = Editor("x")
        with e.group():
            e.insert(1, "y")
            e.insert(2, "z")
            e.delete(0, 1)
        self.assertEqual(e.text, "yz")
        e.undo()
        self.assertEqual(e.text, "x")
        self.assertFalse(e.can_undo)
        e.redo()
        self.assertEqual(e.text, "yz")

    def test_nested_groups_collapse_into_the_outer(self):
        e = Editor("")
        with e.group():
            e.insert(0, "a")
            with e.group():
                e.insert(1, "b")
            e.insert(2, "c")
        self.assertEqual(e.text, "abc")
        e.undo()
        self.assertEqual(e.text, "")

    def test_group_rolls_back_on_exception(self):
        e = Editor("base")
        with self.assertRaises(RuntimeError):
            with e.group():
                e.insert(4, "!")
                raise RuntimeError("boom")
        self.assertEqual(e.text, "base")
        self.assertFalse(e.can_undo)

    def test_empty_group_adds_nothing(self):
        e = Editor("a")
        with e.group():
            pass
        self.assertFalse(e.can_undo)

    def test_history_limit(self):
        e = Editor("", max_history=3)
        for ch in "abcde":
            e.insert(len(e.text), ch)
        for _ in range(10):
            e.undo()
        self.assertEqual(e.text, "ab")
