import asyncio
import inspect
import threading
import time
import unittest

from . import (
    SafeCounter,
    collect,
    countdown_async,
    first_success,
    gather_limited,
    parallel_map,
    threaded_pipeline,
    with_timeout,
    worker_pool,
)


class ParallelMapTests(unittest.TestCase):
    def test_order_is_preserved(self):
        def slow_first(x):
            time.sleep(0.03 if x == 0 else 0)
            return x * 10

        self.assertEqual(parallel_map(slow_first, range(5)), [0, 10, 20, 30, 40])

    def test_really_parallel(self):
        barrier = threading.Barrier(4, timeout=2)  # без 4 одновременных потоков -> BrokenBarrierError
        self.assertEqual(parallel_map(lambda x: (barrier.wait(), x)[1], [1, 2, 3, 4], workers=4), [1, 2, 3, 4])

    def test_empty_and_returns_list(self):
        self.assertEqual(parallel_map(str, []), [])
        self.assertIsInstance(parallel_map(str, [1]), list)

    def test_first_error_by_order_is_raised(self):
        def f(x):
            if x in (2, 4):
                raise ValueError(f"bad {x}")
            return x

        with self.assertRaisesRegex(ValueError, "bad 2"):
            parallel_map(f, range(6))

    def test_invalid_workers(self):
        for w in (0, -1):
            with self.subTest(workers=w), self.assertRaises(ValueError):
                parallel_map(str, [1], workers=w)


class SafeCounterTests(unittest.TestCase):
    def test_starts_at_zero_and_increments(self):
        c = SafeCounter()
        self.assertEqual(c.value, 0)
        self.assertEqual(c.increment(), 1)
        self.assertEqual(c.increment(5), 6)
        self.assertEqual(c.value, 6)

    def test_many_threads(self):
        c = SafeCounter()

        def work():
            for _ in range(5000):
                c.increment()

        threads = [threading.Thread(target=work) for _ in range(8)]
        for t in threads:
            t.start()
        for t in threads:
            t.join()
        self.assertEqual(c.value, 40_000)

    def test_independent_instances(self):
        a, b = SafeCounter(), SafeCounter()
        a.increment()
        self.assertEqual((a.value, b.value), (1, 0))


class ThreadedPipelineTests(unittest.TestCase):
    def test_order_and_results(self):
        self.assertEqual(threaded_pipeline(range(10), lambda x: x + 1, workers=3), list(range(1, 11)))
        self.assertEqual(threaded_pipeline([], str), [])

    def test_never_more_workers_than_asked(self):
        idents = set()
        lock = threading.Lock()

        def fn(x):
            with lock:
                idents.add(threading.get_ident())
            time.sleep(0.005)
            return x

        threaded_pipeline(range(20), fn, workers=3)
        self.assertTrue(1 <= len(idents) <= 3, idents)

    def test_really_parallel(self):
        barrier = threading.Barrier(3, timeout=2)
        self.assertEqual(threaded_pipeline([1, 2, 3], lambda x: (barrier.wait(), x)[1], workers=3), [1, 2, 3])

    def test_errors_do_not_stop_others_and_lowest_index_wins(self):
        seen = []
        lock = threading.Lock()

        def fn(x):
            with lock:
                seen.append(x)
            if x in (5, 2):
                raise ValueError(f"bad {x}")
            return x

        with self.assertRaisesRegex(ValueError, "bad 2"):
            threaded_pipeline(range(8), fn, workers=2)
        self.assertEqual(sorted(seen), list(range(8)))

    def test_invalid_workers(self):
        with self.assertRaises(ValueError):
            threaded_pipeline([1], str, workers=0)


class GatherLimitedTests(unittest.IsolatedAsyncioTestCase):
    async def test_order_and_limit(self):
        running = peak = 0

        def make(i):
            async def job():
                nonlocal running, peak
                running += 1
                peak = max(peak, running)
                await asyncio.sleep(0.01)
                running -= 1
                return i

            return job

        self.assertEqual(await gather_limited([make(i) for i in range(7)], 3), list(range(7)))
        self.assertEqual(peak, 3)

    async def test_limit_larger_than_jobs_and_empty(self):
        async def one():
            return 1

        self.assertEqual(await gather_limited([one, one], 10), [1, 1])
        self.assertEqual(await gather_limited([], 2), [])

    async def test_error_is_propagated(self):
        async def bad():
            raise KeyError("k")

        async def good():
            return 1

        with self.assertRaises(KeyError):
            await gather_limited([good, bad], 2)

    async def test_invalid_limit(self):
        with self.assertRaises(ValueError):
            await gather_limited([], 0)


class FirstSuccessTests(unittest.IsolatedAsyncioTestCase):
    async def test_fastest_success_wins_and_losers_are_cancelled(self):
        cancelled = []

        def slow_ok():
            async def job():
                try:
                    await asyncio.sleep(1)
                except asyncio.CancelledError:
                    cancelled.append("slow")
                    raise
                return "slow"

            return job()

        async def fast_fail():
            await asyncio.sleep(0.005)
            raise ValueError("fail")

        async def medium_ok():
            await asyncio.sleep(0.02)
            return "medium"

        self.assertEqual(await first_success([slow_ok, fast_fail, medium_ok]), "medium")
        self.assertEqual(cancelled, ["slow"])  # отмена завершена к моменту возврата

    async def test_all_fail_gives_exception_group(self):
        async def f1():
            raise ValueError("a")

        async def f2():
            await asyncio.sleep(0.005)
            raise KeyError("b")

        with self.assertRaises(ExceptionGroup) as ctx:
            await first_success([f1, f2])
        self.assertEqual(len(ctx.exception.exceptions), 2)
        self.assertEqual({type(e) for e in ctx.exception.exceptions}, {ValueError, KeyError})

    async def test_single_and_empty(self):
        async def one():
            return 7

        self.assertEqual(await first_success([one]), 7)
        with self.assertRaises(ValueError):
            await first_success([])


class WithTimeoutTests(unittest.IsolatedAsyncioTestCase):
    async def test_fast_returns_value(self):
        async def job():
            await asyncio.sleep(0.001)
            return "done"

        self.assertEqual(await with_timeout(job, 1), "done")

    async def test_slow_returns_default_and_is_cancelled(self):
        cancelled = []

        async def slow():
            try:
                await asyncio.sleep(5)
            except asyncio.CancelledError:
                cancelled.append(True)
                raise

        self.assertEqual(await with_timeout(slow, 0.01, default="dflt"), "dflt")
        self.assertIsNone(await with_timeout(slow, 0.01))
        self.assertEqual(cancelled, [True, True])

    async def test_errors_propagate(self):
        async def bad():
            raise ValueError("x")

        with self.assertRaises(ValueError):
            await with_timeout(bad, 1)


class WorkerPoolTests(unittest.IsolatedAsyncioTestCase):
    async def test_order_and_concurrency(self):
        running = peak = 0

        async def fn(x):
            nonlocal running, peak
            running += 1
            peak = max(peak, running)
            await asyncio.sleep(0.01 if x % 2 else 0.001)
            running -= 1
            return x * 2

        self.assertEqual(await worker_pool(range(9), fn, workers=3), [x * 2 for x in range(9)])
        self.assertEqual(peak, 3)

    async def test_fewer_items_than_workers_and_empty(self):
        async def fn(x):
            return x

        self.assertEqual(await worker_pool([1], fn, workers=5), [1])
        self.assertEqual(await worker_pool([], fn), [])

    async def test_error_and_invalid_workers(self):
        async def fn(x):
            if x == 2:
                raise ValueError
            return x

        with self.assertRaises(ValueError):
            await worker_pool(range(4), fn)
        with self.assertRaises(ValueError):
            await worker_pool([1], fn, workers=0)


class AsyncGeneratorTests(unittest.IsolatedAsyncioTestCase):
    async def test_countdown_is_async_generator(self):
        gen = countdown_async(3)
        self.assertTrue(inspect.isasyncgen(gen))
        self.assertEqual([x async for x in gen], [3, 2, 1])

    async def test_countdown_edge_cases(self):
        self.assertEqual([x async for x in countdown_async(0)], [])
        self.assertEqual([x async for x in countdown_async(-2)], [])
        self.assertEqual([x async for x in countdown_async(1)], [1])

    async def test_collect(self):
        self.assertEqual(await collect(countdown_async(4)), [4, 3, 2, 1])
        self.assertEqual(await collect(countdown_async(0)), [])

        async def letters():
            for c in "ab":
                yield c

        self.assertEqual(await collect(letters()), ["a", "b"])


if __name__ == "__main__":
    unittest.main()
