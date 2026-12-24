import asyncio
import unittest

from . import first_success, gather_limited, with_timeout


class GatherLimitedTests(unittest.IsolatedAsyncioTestCase):
    async def test_results_keep_order_not_completion_order(self):
        async def job(value, delay):
            await asyncio.sleep(delay)
            return value

        factories = [lambda: job("slow", 0.03), lambda: job("fast", 0.0), lambda: job("mid", 0.01)]

        self.assertEqual(await gather_limited(factories, 3), ["slow", "fast", "mid"])

    async def test_never_exceeds_the_limit(self):
        running = 0
        peak = 0

        async def job(i):
            nonlocal running, peak
            running += 1
            peak = max(peak, running)
            await asyncio.sleep(0.005)
            running -= 1
            return i

        result = await gather_limited([lambda i=i: job(i) for i in range(12)], 3)

        self.assertEqual(result, list(range(12)))
        self.assertEqual(peak, 3)

    async def test_limit_one_is_sequential(self):
        order = []

        async def job(i):
            order.append(("start", i))
            await asyncio.sleep(0)
            order.append(("end", i))

        await gather_limited([lambda i=i: job(i) for i in range(3)], 1)

        self.assertEqual(order, [("start", 0), ("end", 0), ("start", 1), ("end", 1), ("start", 2), ("end", 2)])

    async def test_error_cancels_the_others(self):
        cancelled = asyncio.Event()

        async def slow():
            try:
                await asyncio.sleep(10)
            except asyncio.CancelledError:
                cancelled.set()
                raise

        async def bad():
            await asyncio.sleep(0.01)
            raise KeyError("bad")

        with self.assertRaises(KeyError):
            await gather_limited([slow, bad], 2)

        self.assertTrue(cancelled.is_set())

    async def test_validation_and_empty(self):
        with self.assertRaises(ValueError):
            await gather_limited([], 0)
        self.assertEqual(await gather_limited([], 3), [])


class FirstSuccessTests(unittest.IsolatedAsyncioTestCase):
    async def test_returns_first_success_and_cancels_rest(self):
        cancelled = asyncio.Event()

        async def fast():
            await asyncio.sleep(0.01)
            return "fast"

        async def slow():
            try:
                await asyncio.sleep(10)
            except asyncio.CancelledError:
                cancelled.set()
                raise

        self.assertEqual(await first_success([slow, fast]), "fast")
        self.assertTrue(cancelled.is_set())

    async def test_skips_failures(self):
        async def bad():
            raise ConnectionError("down")

        async def good():
            await asyncio.sleep(0.01)
            return "ok"

        self.assertEqual(await first_success([bad, good]), "ok")

    async def test_all_fail_raises_the_last_error(self):
        async def fail(msg, delay):
            await asyncio.sleep(delay)
            raise RuntimeError(msg)

        with self.assertRaisesRegex(RuntimeError, "second"):
            await first_success([lambda: fail("first", 0.0), lambda: fail("second", 0.02)])

    async def test_empty_list(self):
        with self.assertRaises(ValueError):
            await first_success([])


class WithTimeoutTests(unittest.IsolatedAsyncioTestCase):
    async def test_returns_result_in_time(self):
        async def quick():
            return 5

        self.assertEqual(await with_timeout(quick, 1, "default"), 5)

    async def test_returns_default_and_cancels(self):
        cancelled = asyncio.Event()

        async def slow():
            try:
                await asyncio.sleep(10)
            except asyncio.CancelledError:
                cancelled.set()
                raise

        self.assertEqual(await with_timeout(slow, 0.02, "default"), "default")
        self.assertTrue(cancelled.is_set())

    async def test_propagates_errors(self):
        async def bad():
            raise ValueError("x")

        with self.assertRaises(ValueError):
            await with_timeout(bad, 1, None)

    async def test_inner_timeout_error_is_an_error_not_a_default(self):
        async def inner():
            raise TimeoutError("inner")

        with self.assertRaises(TimeoutError):
            await with_timeout(inner, 1, "default")
