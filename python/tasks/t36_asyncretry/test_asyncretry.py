import asyncio
import unittest

from . import delays, retry_async


class Flaky:
    def __init__(self, failures, error=ConnectionError):
        self.failures, self.error, self.calls = failures, error, 0

    async def __call__(self):
        self.calls += 1
        if self.calls <= self.failures:
            raise self.error(f"fail {self.calls}")
        return "ok"


class Recorder:
    def __init__(self):
        self.sleeps = []

    async def __call__(self, delay):
        self.sleeps.append(delay)


class DelaysTests(unittest.TestCase):
    def test_growth_and_cap(self):
        self.assertEqual(delays(5, 0.1, 2, 0.35), [0.1, 0.2, 0.35, 0.35])
        self.assertEqual(delays(1, 1, 2, 10), [])
        self.assertEqual(delays(0, 1, 2, 10), [])


class RetryTests(unittest.IsolatedAsyncioTestCase):
    async def test_success_after_failures_with_exponential_pauses(self):
        flaky, rec = Flaky(2), Recorder()
        result = await retry_async(flaky, attempts=4, base_delay=0.1, sleep=rec)
        self.assertEqual((result, flaky.calls), ("ok", 3))
        self.assertEqual(rec.sleeps, [0.1, 0.2])

    async def test_first_try_does_not_sleep(self):
        rec = Recorder()
        self.assertEqual(await retry_async(Flaky(0), sleep=rec), "ok")
        self.assertEqual(rec.sleeps, [])

    async def test_last_exception_is_raised_and_no_sleep_after_it(self):
        flaky, rec = Flaky(10), Recorder()
        with self.assertRaisesRegex(ConnectionError, "fail 3"):
            await retry_async(flaky, attempts=3, sleep=rec)
        self.assertEqual((flaky.calls, len(rec.sleeps)), (3, 2))

    async def test_other_exceptions_are_not_retried(self):
        flaky, rec = Flaky(5, error=KeyError), Recorder()
        with self.assertRaises(KeyError):
            await retry_async(flaky, retry_on=(ConnectionError,), sleep=rec)
        self.assertEqual((flaky.calls, rec.sleeps), (1, []))

    async def test_jitter_scales_the_pause(self):
        rec = Recorder()
        await retry_async(Flaky(1), base_delay=1.0, jitter=0.5, rand=lambda: 1.0, sleep=rec)
        await retry_async(Flaky(1), base_delay=1.0, jitter=0.5, rand=lambda: 0.0, sleep=rec)
        await retry_async(Flaky(1), base_delay=1.0, jitter=0.5, rand=lambda: 0.5, sleep=rec)
        self.assertEqual(rec.sleeps, [1.5, 0.5, 1.0])

    async def test_max_delay_caps_before_jitter(self):
        rec = Recorder()
        await retry_async(Flaky(3), attempts=4, base_delay=1, factor=10, max_delay=5, sleep=rec)
        self.assertEqual(rec.sleeps, [1, 5, 5])

    async def test_deadline_stops_waiting(self):
        now = {"t": 0.0}
        flaky, rec = Flaky(10), Recorder()
        with self.assertRaisesRegex(ConnectionError, "fail 2"):
            await retry_async(flaky, attempts=10, base_delay=1.0, factor=2.0, sleep=rec,
                              deadline=1.5, clock=lambda: now["t"])
        self.assertEqual(rec.sleeps, [1.0])
        self.assertEqual(flaky.calls, 2)

    async def test_cancellation_is_never_swallowed(self):
        started = asyncio.Event()
        calls = 0

        async def hang():
            nonlocal calls
            calls += 1
            started.set()
            await asyncio.sleep(10)

        task = asyncio.ensure_future(retry_async(hang, attempts=5, retry_on=(BaseException,)))
        await asyncio.wait_for(started.wait(), 1)
        task.cancel()
        with self.assertRaises(asyncio.CancelledError):
            await task
        self.assertEqual(calls, 1)

    async def test_validation(self):
        with self.assertRaises(ValueError):
            await retry_async(Flaky(0), attempts=0)
