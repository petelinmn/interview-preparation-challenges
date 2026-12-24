import unittest

from . import Transaction, call_counter, captured_log, memoize, once, retry, suppress_errors


class CallCounterTests(unittest.TestCase):
    def test_counts_and_forwards(self):
        @call_counter
        def add(a, b=0):
            """Сложение."""
            return a + b

        self.assertEqual(add.calls, 0)
        self.assertEqual(add(1, b=2), 3)
        self.assertEqual(add(5), 5)
        self.assertEqual(add.calls, 2)

    def test_preserves_metadata(self):
        @call_counter
        def documented():
            """Документация."""

        self.assertEqual((documented.__name__, documented.__doc__), ("documented", "Документация."))

    def test_counts_failing_calls_too(self):
        @call_counter
        def boom():
            raise ValueError

        for _ in range(3):
            with self.assertRaises(ValueError):
                boom()
        self.assertEqual(boom.calls, 3)

    def test_independent_counters(self):
        @call_counter
        def a():
            pass

        @call_counter
        def b():
            pass

        a()
        a()
        b()
        self.assertEqual((a.calls, b.calls), (2, 1))


class MemoizeTests(unittest.TestCase):
    def test_calls_once_per_arguments(self):
        calls = []

        @memoize
        def square(x):
            calls.append(x)
            return x * x

        self.assertEqual((square(4), square(4), square(5)), (16, 16, 25))
        self.assertEqual(calls, [4, 5])

    def test_keyword_arguments(self):
        calls = []

        @memoize
        def f(a, b=0):
            calls.append((a, b))
            return a + b

        self.assertEqual((f(1, b=2), f(1, b=2)), (3, 3))
        self.assertEqual(len(calls), 1)

    def test_none_result_is_cached(self):
        calls = []

        @memoize
        def nothing(x):
            calls.append(x)

        nothing(1)
        nothing(1)
        self.assertEqual(len(calls), 1)

    def test_cache_clear_and_cache_dict(self):
        calls = []

        @memoize
        def f(x):
            calls.append(x)
            return x

        f(1)
        self.assertEqual(len(f.cache), 1)
        f.cache_clear()
        self.assertEqual(len(f.cache), 0)
        f(1)
        self.assertEqual(calls, [1, 1])

    def test_unhashable_arguments_fail(self):
        @memoize
        def f(x):
            return len(x)

        with self.assertRaises(TypeError):
            f([1, 2])

    def test_preserves_name(self):
        @memoize
        def named():
            pass

        self.assertEqual(named.__name__, "named")


class RetryTests(unittest.TestCase):
    def test_succeeds_after_failures(self):
        calls = []

        @retry(attempts=3)
        def flaky():
            calls.append(1)
            if len(calls) < 3:
                raise ValueError(f"fail {len(calls)}")
            return "ok"

        self.assertEqual(flaky(), "ok")
        self.assertEqual(len(calls), 3)

    def test_raises_last_error(self):
        calls = []

        @retry(attempts=2)
        def always():
            calls.append(1)
            raise ValueError(f"fail {len(calls)}")

        with self.assertRaises(ValueError) as ctx:
            always()
        self.assertEqual(str(ctx.exception), "fail 2")

    def test_unlisted_exceptions_are_not_caught(self):
        calls = []

        @retry(attempts=5, exceptions=(ValueError,))
        def wrong():
            calls.append(1)
            raise KeyError("k")

        with self.assertRaises(KeyError):
            wrong()
        self.assertEqual(len(calls), 1)

    def test_arguments_and_name(self):
        @retry()
        def add(a, b):
            return a + b

        self.assertEqual(add(1, b=2), 3)
        self.assertEqual(add.__name__, "add")

    def test_invalid_attempts(self):
        with self.assertRaises(ValueError):
            retry(attempts=0)

    def test_state_is_per_call(self):
        results = iter([ValueError("a"), ValueError("b"), "ok", ValueError("c"), "ok2"])

        @retry(attempts=3)
        def f():
            r = next(results)
            if isinstance(r, Exception):
                raise r
            return r

        self.assertEqual(f(), "ok")
        self.assertEqual(f(), "ok2")  # второй вызов получает свои три попытки


class OnceTests(unittest.TestCase):
    def test_runs_once(self):
        calls = []

        @once
        def init(x):
            calls.append(x)
            return x * 2

        self.assertEqual(init(5), 10)
        self.assertEqual(init(100), 10)  # аргументы игнорируются
        self.assertEqual(calls, [5])

    def test_none_result(self):
        calls = []

        @once
        def init():
            calls.append(1)

        init()
        init()
        self.assertEqual(len(calls), 1)


class TransactionTests(unittest.TestCase):
    def test_commit_on_success(self):
        store = {"a": 1}
        with Transaction(store) as tx:
            self.assertIs(tx, store)
            tx["b"] = 2
            del tx["a"]
        self.assertEqual(store, {"b": 2})

    def test_rollback_on_error_in_place(self):
        store = {"a": 1}
        original_id = id(store)
        with self.assertRaises(ValueError):
            with Transaction(store) as tx:
                tx["a"] = 100
                tx["new"] = 1
                raise ValueError("boom")
        self.assertEqual(store, {"a": 1})
        self.assertEqual(id(store), original_id)

    def test_rollback_restores_deleted_keys(self):
        store = {"a": 1, "b": 2}
        try:
            with Transaction(store):
                store.clear()
                raise ValueError
        except ValueError:
            pass
        self.assertEqual(store, {"a": 1, "b": 2})

    def test_exception_propagates_unchanged(self):
        with self.assertRaises(KeyError) as ctx:
            with Transaction({}):
                raise KeyError("original")
        self.assertEqual(ctx.exception.args, ("original",))


class CapturedLogTests(unittest.TestCase):
    def test_normal(self):
        log = []
        with captured_log(log, "x") as value:
            self.assertIs(value, log)
            log.append("body")
        self.assertEqual(log, ["enter x", "body", "exit x"])

    def test_exit_logged_on_error_and_error_propagates(self):
        log = []
        with self.assertRaises(ValueError):
            with captured_log(log, "x"):
                raise ValueError
        self.assertEqual(log, ["enter x", "exit x"])

    def test_nested(self):
        log = []
        with captured_log(log, "a"), captured_log(log, "b"):
            pass
        self.assertEqual(log, ["enter a", "enter b", "exit b", "exit a"])


class SuppressErrorsTests(unittest.TestCase):
    def test_suppresses_listed(self):
        with suppress_errors(KeyError):
            {}["x"]
        with suppress_errors(KeyError, ValueError):
            int("x")

    def test_subclasses_are_suppressed(self):
        with suppress_errors(LookupError):
            [][1]

    def test_other_exceptions_propagate(self):
        with self.assertRaises(TypeError):
            with suppress_errors(KeyError):
                1 + "a"

    def test_no_arguments_suppresses_nothing(self):
        with self.assertRaises(ValueError):
            with suppress_errors():
                raise ValueError

    def test_code_after_error_is_skipped_but_execution_continues_outside(self):
        marks = []
        with suppress_errors(ValueError):
            marks.append("before")
            raise ValueError
            marks.append("never")  # noqa: F841
        marks.append("after")
        self.assertEqual(marks, ["before", "after"])


if __name__ == "__main__":
    unittest.main()
