"""Примеры к уроку 16. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l16_concurrency.test_demo -v
"""
import asyncio
import queue
import threading
import unittest
from concurrent.futures import ThreadPoolExecutor, as_completed


class ThreadDemo(unittest.TestCase):
    def test_thread_start_join(self):
        results = []
        t = threading.Thread(target=lambda a, b: results.append(a + b), args=(1, 2))
        t.start()
        t.join()
        self.assertEqual(results, [3])

    def test_lock_protects_shared_state(self):
        total = 0
        lock = threading.Lock()

        def work():
            nonlocal total
            for _ in range(1000):
                with lock:
                    total += 1

        threads = [threading.Thread(target=work) for _ in range(4)]
        for t in threads:
            t.start()
        for t in threads:
            t.join()
        self.assertEqual(total, 4000)

    def test_executor_map_submit_and_errors(self):
        with ThreadPoolExecutor(max_workers=3) as ex:
            self.assertEqual(list(ex.map(lambda x: x * x, range(5))), [0, 1, 4, 9, 16])  # порядок сохраняется
            future = ex.submit(pow, 2, 10)
            self.assertEqual(future.result(), 1024)

            def boom():
                raise ValueError("bad")

            failing = ex.submit(boom)
            with self.assertRaises(ValueError):  # исключение всплывает при чтении результата
                failing.result()
            futures = {ex.submit(str, i): i for i in range(3)}
            self.assertEqual(sorted(f.result() for f in as_completed(futures)), ["0", "1", "2"])

    def test_event_and_queue_producer_consumer(self):
        q = queue.Queue()
        got = []

        def consumer():
            while (item := q.get()) is not None:  # None — сигнал «конец»
                got.append(item)

        t = threading.Thread(target=consumer)
        t.start()
        for i in range(3):
            q.put(i)
        q.put(None)
        t.join()
        self.assertEqual(got, [0, 1, 2])

        ready = threading.Event()
        self.assertFalse(ready.wait(timeout=0.01))  # таймаут -> False
        threading.Thread(target=ready.set).start()
        self.assertTrue(ready.wait(timeout=2))

    def test_barrier_proves_parallelism(self):
        barrier = threading.Barrier(3, timeout=2)  # пройдут только если 3 потока ждут одновременно
        with ThreadPoolExecutor(max_workers=3) as ex:
            list(ex.map(lambda _: barrier.wait(), range(3)))


class AsyncDemo(unittest.IsolatedAsyncioTestCase):
    async def test_gather_and_tasks(self):
        async def work(x):
            await asyncio.sleep(0)
            return x * 2

        self.assertEqual(await asyncio.gather(work(1), work(2), work(3)), [2, 4, 6])  # порядок входа
        task = asyncio.create_task(work(5))
        self.assertEqual(await task, 10)

    async def test_sequential_vs_concurrent(self):
        order = []

        async def step(name, delay):
            order.append(f"start {name}")
            await asyncio.sleep(delay)
            order.append(f"end {name}")

        await asyncio.gather(step("a", 0.02), step("b", 0.01))
        self.assertEqual(order, ["start a", "start b", "end b", "end a"])  # b закончился раньше

    async def test_timeouts(self):
        with self.assertRaises(TimeoutError):
            await asyncio.wait_for(asyncio.sleep(1), timeout=0.01)
        with self.assertRaises(TimeoutError):
            async with asyncio.timeout(0.01):
                await asyncio.sleep(1)

    async def test_cancellation_is_an_exception(self):
        cleaned = []

        async def long():
            try:
                await asyncio.sleep(10)
            finally:
                cleaned.append("cleanup")  # finally выполняется и при отмене

        task = asyncio.create_task(long())
        await asyncio.sleep(0)  # дать задаче стартовать
        task.cancel()
        with self.assertRaises(asyncio.CancelledError):
            await task
        self.assertTrue(task.cancelled())
        self.assertEqual(cleaned, ["cleanup"])

    async def test_semaphore(self):
        sem = asyncio.Semaphore(2)
        running = peak = 0

        async def job():
            nonlocal running, peak
            async with sem:
                running += 1
                peak = max(peak, running)
                await asyncio.sleep(0.01)
                running -= 1

        await asyncio.gather(*(job() for _ in range(6)))
        self.assertEqual(peak, 2)

    async def test_taskgroup_and_exception_groups(self):
        async def ok(x):
            return x

        async with asyncio.TaskGroup() as tg:
            t1 = tg.create_task(ok(1))
            t2 = tg.create_task(ok(2))
        self.assertEqual((t1.result(), t2.result()), (1, 2))

        async def boom():
            raise ValueError("x")

        caught = []
        try:
            async with asyncio.TaskGroup() as tg:
                tg.create_task(boom())
        except* ValueError as group:
            caught = [str(e) for e in group.exceptions]
        self.assertEqual(caught, ["x"])

    async def test_to_thread_and_async_iteration(self):
        self.assertEqual(await asyncio.to_thread(sum, [1, 2, 3]), 6)  # блокирующее — в поток

        async def numbers(n):
            for i in range(n):
                await asyncio.sleep(0)
                yield i

        self.assertEqual([x async for x in numbers(3)], [0, 1, 2])


if __name__ == "__main__":
    unittest.main()
