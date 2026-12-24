import unittest

from . import count_calls, retry


class Flaky:
    def __init__(self, failures, error=ConnectionError):
        self.failures = failures
        self.error = error
        self.calls = 0

    def __call__(self, value=1):
        """flaky doc"""
        self.calls += 1
        if self.calls <= self.failures:
            raise self.error(f"fail {self.calls}")
        return value * 10


class RetryTests(unittest.TestCase):
    def test_succeeds_after_failures(self):
        flaky = Flaky(2)
        sleeps = []
        wrapped = retry(3, sleep=sleeps.append, delay=0.5)(flaky)

        self.assertEqual(wrapped(4), 40)
        self.assertEqual(flaky.calls, 3)
        self.assertEqual(sleeps, [0.5, 0.5])

    def test_raises_last_exception_after_all_attempts(self):
        flaky = Flaky(10)
        wrapped = retry(3, sleep=lambda _: None)(flaky)

        with self.assertRaises(ConnectionError) as ctx:
            wrapped()

        self.assertEqual(str(ctx.exception), "fail 3")
        self.assertEqual(flaky.calls, 3)

    def test_no_sleep_after_the_last_attempt(self):
        sleeps = []
        wrapped = retry(3, sleep=sleeps.append, delay=1)(Flaky(10))

        with self.assertRaises(ConnectionError):
            wrapped()

        self.assertEqual(len(sleeps), 2)

    def test_other_exceptions_are_not_retried(self):
        flaky = Flaky(5, error=KeyError)
        wrapped = retry(3, exceptions=(ConnectionError,), sleep=lambda _: None)(flaky)

        with self.assertRaises(KeyError):
            wrapped()

        self.assertEqual(flaky.calls, 1)

    def test_first_try_success_does_not_sleep(self):
        sleeps = []
        wrapped = retry(5, sleep=sleeps.append)(Flaky(0))

        self.assertEqual(wrapped(), 10)
        self.assertEqual(sleeps, [])

    def test_validates_times_when_decorating(self):
        with self.assertRaises(ValueError):
            retry(0)
        with self.assertRaises(ValueError):
            retry(-1)

    def test_preserves_metadata_and_arguments(self):
        @retry(2, sleep=lambda _: None)
        def add(a, b=0):
            """adds"""
            return a + b

        self.assertEqual(add.__name__, "add")
        self.assertEqual(add.__doc__, "adds")
        self.assertEqual(add(1, b=2), 3)

    def test_single_attempt_means_no_retries(self):
        flaky = Flaky(1)
        with self.assertRaises(ConnectionError):
            retry(1)(flaky)()
        self.assertEqual(flaky.calls, 1)


class CountCallsTests(unittest.TestCase):
    def test_counts_calls(self):
        @count_calls
        def double(x):
            """doubles"""
            return x * 2

        self.assertEqual(double.calls, 0)
        self.assertEqual(double(2), 4)
        double(3)
        self.assertEqual(double.calls, 2)
        self.assertEqual(double.__name__, "double")
        self.assertEqual(double.__doc__, "doubles")

    def test_failed_calls_are_counted_too(self):
        @count_calls
        def boom():
            raise RuntimeError

        for _ in range(3):
            with self.assertRaises(RuntimeError):
                boom()

        self.assertEqual(boom.calls, 3)

    def test_counters_are_independent_per_function(self):
        @count_calls
        def a():
            pass

        @count_calls
        def b():
            pass

        a()
        a()
        b()

        self.assertEqual((a.calls, b.calls), (2, 1))

    def test_works_with_kwargs(self):
        @count_calls
        def greet(name, greeting="hi"):
            return f"{greeting} {name}"

        self.assertEqual(greet("x", greeting="yo"), "yo x")

    def test_composes_with_retry(self):
        flaky = Flaky(2)
        counted = count_calls(retry(5, sleep=lambda _: None)(flaky))

        counted()

        self.assertEqual(counted.calls, 1)
        self.assertEqual(flaky.calls, 3)
