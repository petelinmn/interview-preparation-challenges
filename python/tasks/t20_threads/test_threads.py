import threading
import unittest

from . import WorkerPool


class WorkerPoolTests(unittest.TestCase):
    def test_results_and_map_order(self):
        with WorkerPool(3, lambda x: x * 2) as pool:
            self.assertEqual(pool.map(range(20)), [x * 2 for x in range(20)])

    def test_submit_returns_future(self):
        with WorkerPool(2, lambda x: x + 1) as pool:
            self.assertEqual(pool.submit(1).result(timeout=5), 2)

    def test_exception_goes_to_future_and_worker_survives(self):
        def handler(x):
            if x == 0:
                raise ValueError("zero")
            return x

        with WorkerPool(1, handler) as pool:
            bad = pool.submit(0)
            good = pool.submit(5)
            with self.assertRaises(ValueError):
                bad.result(timeout=5)
            self.assertEqual(good.result(timeout=5), 5)

    def test_map_propagates_exceptions(self):
        def handler(x):
            if x == 3:
                raise KeyError("3")
            return x

        with WorkerPool(2, handler) as pool:
            with self.assertRaises(KeyError):
                pool.map(range(5))

    def test_concurrency_never_exceeds_worker_count(self):
        lock = threading.Lock()
        state = {"running": 0, "peak": 0}
        barrier_event = threading.Event()

        def handler(_):
            with lock:
                state["running"] += 1
                state["peak"] = max(state["peak"], state["running"])
            barrier_event.wait(0.05)
            with lock:
                state["running"] -= 1

        with WorkerPool(3, handler) as pool:
            pool.map(range(12))
        self.assertLessEqual(state["peak"], 3)
        self.assertGreaterEqual(state["peak"], 2)

    def test_close_finishes_accepted_work(self):
        done = []
        gate = threading.Event()

        def handler(x):
            gate.wait(5)
            done.append(x)

        pool = WorkerPool(2, handler)
        futures = [pool.submit(i) for i in range(6)]
        closer = threading.Thread(target=pool.close)
        closer.start()
        gate.set()
        closer.join(5)
        self.assertFalse(closer.is_alive())
        for f in futures:
            f.result(timeout=5)
        self.assertEqual(sorted(done), list(range(6)))

    def test_submit_after_close_fails_and_close_is_idempotent(self):
        pool = WorkerPool(1, lambda x: x)
        pool.close()
        pool.close()
        with self.assertRaises(RuntimeError):
            pool.submit(1)

    def test_threads_stop_after_close(self):
        before = threading.active_count()
        pool = WorkerPool(4, lambda x: x)
        self.assertEqual(threading.active_count(), before + 4)
        pool.close()
        self.assertEqual(threading.active_count(), before)

    def test_validation(self):
        with self.assertRaises(ValueError):
            WorkerPool(0, lambda x: x)

    def test_many_tasks_do_not_lose_results(self):
        with WorkerPool(8, lambda x: x) as pool:
            self.assertEqual(sum(pool.map(range(2000))), sum(range(2000)))
