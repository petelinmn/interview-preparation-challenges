import asyncio
import unittest

from . import run_pipeline


class PipelineTests(unittest.IsolatedAsyncioTestCase):
    async def test_results_keep_source_order(self):
        async def handler(x):
            await asyncio.sleep(0.01 * (5 - x))
            return x * 10

        self.assertEqual(await run_pipeline(range(5), handler, workers=5), [0, 10, 20, 30, 40])

    async def test_async_source(self):
        async def source():
            for i in range(4):
                yield i

        async def handler(x):
            return x + 1

        self.assertEqual(await run_pipeline(source(), handler), [1, 2, 3, 4])

    async def test_empty_source(self):
        async def handler(x):
            return x

        self.assertEqual(await run_pipeline([], handler), [])

    async def test_concurrency_limit(self):
        running = peak = 0

        async def handler(x):
            nonlocal running, peak
            running += 1
            peak = max(peak, running)
            await asyncio.sleep(0.005)
            running -= 1
            return x

        await run_pipeline(range(20), handler, workers=4)
        self.assertEqual(peak, 4)

    async def test_backpressure_limits_how_far_the_source_runs_ahead(self):
        produced = 0
        gate = asyncio.Event()

        def source():
            nonlocal produced
            for i in range(100):
                produced += 1
                yield i

        async def handler(x):
            await gate.wait()
            return x

        task = asyncio.ensure_future(run_pipeline(source(), handler, workers=2, queue_size=3))
        await asyncio.sleep(0.05)
        self.assertLessEqual(produced, 3 + 2 + 1)
        gate.set()
        self.assertEqual(await task, list(range(100)))

    async def test_error_stops_everything_without_dangling_tasks(self):
        started = []

        async def handler(x):
            started.append(x)
            if x == 3:
                raise KeyError("boom")
            await asyncio.sleep(0.01)
            return x

        with self.assertRaises(KeyError):
            await run_pipeline(range(1000), handler, workers=3, queue_size=2)
        self.assertLess(len(started), 1000)
        await asyncio.sleep(0.05)
        others = [t for t in asyncio.all_tasks() if t is not asyncio.current_task()]
        self.assertEqual(others, [])

    async def test_validation(self):
        async def handler(x):
            return x

        for kwargs in [dict(workers=0), dict(queue_size=0)]:
            with self.assertRaises(ValueError):
                await run_pipeline([1], handler, **kwargs)
