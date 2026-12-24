import unittest

from . import AppError, NotFoundError, ValidationError, find_user, parse_age, retry, run_all, safe_int, with_cleanup


class ParseAgeTests(unittest.TestCase):
    def test_ok(self):
        for text, want in [("30", 30), ("  0 ", 0), ("150", 150), ("+7", 7)]:
            with self.subTest(text=text):
                self.assertEqual(parse_age(text), want)

    def test_messages(self):
        cases = [("", "empty"), ("   ", "empty"), ("abc", "not a number"), ("1.5", "not a number"), ("151", "out of range"), ("-1", "out of range")]
        for text, message in cases:
            with self.subTest(text=text):
                with self.assertRaises(ValidationError) as ctx:
                    parse_age(text)
                self.assertEqual(str(ctx.exception), message)

    def test_is_catchable_as_app_error(self):
        with self.assertRaises(AppError):
            parse_age("x")

    def test_cause_is_kept_for_bad_number(self):
        with self.assertRaises(ValidationError) as ctx:
            parse_age("abc")
        self.assertIsInstance(ctx.exception.__cause__, ValueError)


class FindUserTests(unittest.TestCase):
    USERS = {1: "ann", 2: "bob"}

    def test_found(self):
        self.assertEqual(find_user(self.USERS, 2), "bob")

    def test_not_found(self):
        with self.assertRaises(NotFoundError) as ctx:
            find_user(self.USERS, 99)
        self.assertEqual(ctx.exception.what, 99)
        self.assertEqual(str(ctx.exception), "99 not found")
        self.assertIsInstance(ctx.exception, AppError)

    def test_falsy_values_are_found(self):
        self.assertEqual(find_user({0: ""}, 0), "")


class SafeIntTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(safe_int("42"), 42)
        self.assertEqual(safe_int(" -7 "), -7)
        self.assertIsNone(safe_int("x"))
        self.assertEqual(safe_int("x", 0), 0)
        self.assertEqual(safe_int("", -1), -1)
        self.assertEqual(safe_int(None, 5), 5)
        self.assertEqual(safe_int([1], 5), 5)
        self.assertEqual(safe_int("3.5", 9), 9)


class RunAllTests(unittest.TestCase):
    def test_mixed(self):
        def boom():
            raise ValueError("boom")

        results, errors = run_all([lambda: 1, boom, lambda: 2, lambda: 1 / 0])
        self.assertEqual(results, [1, 2])
        self.assertEqual([type(e) for e in errors], [ValueError, ZeroDivisionError])

    def test_empty(self):
        self.assertEqual(run_all([]), ([], []))

    def test_keyboard_interrupt_passes_through(self):
        def interrupt():
            raise KeyboardInterrupt

        with self.assertRaises(KeyboardInterrupt):
            run_all([interrupt])

    def test_returned_none_is_still_a_result(self):
        self.assertEqual(run_all([lambda: None]), ([None], []))


class RetryTests(unittest.TestCase):
    def test_returns_first_success(self):
        calls = []

        def flaky():
            calls.append(1)
            if len(calls) < 3:
                raise ValueError(f"fail {len(calls)}")
            return "ok"

        self.assertEqual(retry(flaky, 5), "ok")
        self.assertEqual(len(calls), 3)

    def test_raises_last_error(self):
        calls = []

        def always():
            calls.append(1)
            raise ValueError(f"fail {len(calls)}")

        with self.assertRaises(ValueError) as ctx:
            retry(always, 3)
        self.assertEqual(str(ctx.exception), "fail 3")
        self.assertEqual(len(calls), 3)

    def test_other_exceptions_are_not_retried(self):
        calls = []

        def wrong():
            calls.append(1)
            raise KeyError("k")

        with self.assertRaises(KeyError):
            retry(wrong, 5, exceptions=(ValueError,))
        self.assertEqual(len(calls), 1)

    def test_invalid_attempts_do_not_call_fn(self):
        calls = []
        with self.assertRaises(ValueError):
            retry(lambda: calls.append(1), 0)
        self.assertEqual(calls, [])

    def test_single_attempt(self):
        self.assertEqual(retry(lambda: 5, 1), 5)


class WithCleanupTests(unittest.TestCase):
    def test_cleanup_after_success(self):
        log = []
        result = with_cleanup(lambda: log.append("action") or 42, lambda: log.append("cleanup"))
        self.assertEqual(result, 42)
        self.assertEqual(log, ["action", "cleanup"])

    def test_cleanup_after_error_and_error_propagates(self):
        log = []

        def action():
            log.append("action")
            raise ValueError("bad")

        with self.assertRaises(ValueError):
            with_cleanup(action, lambda: log.append("cleanup"))
        self.assertEqual(log, ["action", "cleanup"])

    def test_cleanup_not_called_before_action(self):
        order = []
        with_cleanup(lambda: order.append("a"), lambda: order.append("c"))
        self.assertEqual(order, ["a", "c"])


if __name__ == "__main__":
    unittest.main()
