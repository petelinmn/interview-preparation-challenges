import unittest

from . import Transaction, suppress_and_collect, timer


class TransactionTests(unittest.TestCase):
    def test_commit_on_success(self):
        store = {"a": 1}
        with Transaction(store) as tx:
            tx.data["a"] = 2
            tx.data["b"] = 3

        self.assertEqual(store, {"a": 2, "b": 3})

    def test_store_is_untouched_inside_the_block(self):
        store = {"a": 1}
        with Transaction(store) as tx:
            tx.data["a"] = 2
            self.assertEqual(store, {"a": 1})

    def test_rollback_on_error_and_error_propagates(self):
        store = {"a": 1}
        with self.assertRaises(ValueError):
            with Transaction(store) as tx:
                tx.data["a"] = 99
                raise ValueError("boom")

        self.assertEqual(store, {"a": 1})

    def test_deletions_are_committed(self):
        store = {"a": 1, "b": 2}
        with Transaction(store) as tx:
            del tx.data["a"]

        self.assertEqual(store, {"b": 2})

    def test_nested_values_are_isolated(self):
        class Boom(Exception):
            pass

        store = {"items": [1, 2]}
        with self.assertRaises(Boom):
            with Transaction(store) as tx:
                tx.data["items"].append(3)
                self.assertEqual(store["items"], [1, 2])
                raise Boom

        self.assertEqual(store, {"items": [1, 2]})

    def test_same_dict_object_is_updated(self):
        store = {"a": 1}
        alias = store
        with Transaction(store) as tx:
            tx.data["a"] = 5

        self.assertIs(alias, store)
        self.assertEqual(alias["a"], 5)

    def test_cannot_be_reused(self):
        tx = Transaction({})
        with tx:
            pass
        with self.assertRaises(RuntimeError):
            with tx:
                pass


class TimerTests(unittest.TestCase):
    def make_clock(self, *values):
        it = iter(values)
        return lambda: next(it)

    def test_measures_elapsed(self):
        with timer(self.make_clock(10.0, 12.5)) as t:
            self.assertIsNone(t.elapsed)

        self.assertEqual(t.elapsed, 2.5)

    def test_measures_even_when_block_fails(self):
        holder = {}
        with self.assertRaises(KeyError):
            with timer(self.make_clock(1.0, 4.0)) as t:
                holder["t"] = t
                raise KeyError("x")

        self.assertEqual(holder["t"].elapsed, 3.0)


class SuppressAndCollectTests(unittest.TestCase):
    def test_collects_listed_types(self):
        errors = []
        with suppress_and_collect(errors, KeyError, ValueError):
            raise KeyError("k")

        self.assertEqual(len(errors), 1)
        self.assertIsInstance(errors[0], KeyError)

    def test_other_types_propagate_and_are_not_collected(self):
        errors = []
        with self.assertRaises(TypeError):
            with suppress_and_collect(errors, KeyError):
                raise TypeError("t")

        self.assertEqual(errors, [])

    def test_default_suppresses_any_exception(self):
        errors = []
        with suppress_and_collect(errors):
            raise RuntimeError("r")

        self.assertEqual([str(e) for e in errors], ["r"])

    def test_no_error_collects_nothing_and_code_after_runs(self):
        errors = []
        with suppress_and_collect(errors):
            pass

        self.assertEqual(errors, [])

    def test_keyboard_interrupt_is_not_swallowed_by_default(self):
        errors = []
        with self.assertRaises(KeyboardInterrupt):
            with suppress_and_collect(errors):
                raise KeyboardInterrupt

        self.assertEqual(errors, [])
