import threading
import unittest

from . import CacheInfo, memoize


class MemoizeTests(unittest.TestCase):
    def setUp(self):
        self.calls = []

    def make(self, **kwargs):
        calls = self.calls

        @memoize(**kwargs)
        def add(a, b=0):
            """adds"""
            calls.append((a, b))
            return a + b

        return add

    def test_caches_and_counts(self):
        add = self.make()
        self.assertEqual((add(1, 2), add(1, 2), add(1, 2)), (3, 3, 3))
        self.assertEqual(len(self.calls), 1)
        self.assertEqual(add.cache_info(), CacheInfo(hits=2, misses=1, maxsize=128, currsize=1))

    def test_kwargs_order_does_not_matter(self):
        @memoize()
        def f(**kw):
            self.calls.append(kw)
            return 1

        f(a=1, b=2)
        f(b=2, a=1)
        self.assertEqual(len(self.calls), 1)

    def test_positional_and_keyword_are_different_keys(self):
        add = self.make()
        add(1, 2)
        add(1, b=2)
        self.assertEqual(len(self.calls), 2)

    def test_lru_eviction(self):
        add = self.make(maxsize=2)
        add(1)
        add(2)
        add(1)
        add(3)
        self.calls.clear()
        add(1)
        self.assertEqual(self.calls, [])
        add(2)
        self.assertEqual(self.calls, [(2, 0)])

    def test_maxsize_zero_and_none(self):
        zero = self.make(maxsize=0)
        zero(1)
        zero(1)
        self.assertEqual(len(self.calls), 2)
        self.assertEqual(zero.cache_info().currsize, 0)
        self.calls.clear()
        unlimited = self.make(maxsize=None)
        for i in range(500):
            unlimited(i)
        self.assertEqual(unlimited.cache_info().currsize, 500)

    def test_exceptions_are_not_cached_but_none_is(self):
        state = {"n": 0}

        @memoize()
        def flaky(x):
            state["n"] += 1
            if state["n"] == 1:
                raise RuntimeError
            return None

        with self.assertRaises(RuntimeError):
            flaky(1)
        self.assertIsNone(flaky(1))
        self.assertIsNone(flaky(1))
        self.assertEqual(state["n"], 2)

    def test_unhashable_arguments(self):
        add = self.make()
        with self.assertRaises(TypeError):
            add([1])

    def test_bare_decorator_and_metadata(self):
        @memoize
        def twice(x):
            """doc"""
            return 2 * x

        self.assertEqual((twice(2), twice.__name__, twice.__doc__), (4, "twice", "doc"))
        self.assertEqual(twice.cache_info().maxsize, 128)

    def test_clear(self):
        add = self.make()
        add(1)
        add.cache_clear()
        self.assertEqual(add.cache_info(), CacheInfo(0, 0, 128, 0))
        add(1)
        self.assertEqual(len(self.calls), 2)

    def test_recursion_benefits(self):
        @memoize(maxsize=None)
        def fib(n):
            return n if n < 2 else fib(n - 1) + fib(n - 2)

        self.assertEqual(fib(80), 23416728348467685)
        self.assertEqual(fib.cache_info().misses, 81)

    def test_thread_safety_of_the_structure(self):
        @memoize(maxsize=16)
        def square(x):
            return x * x

        def work():
            for i in range(2000):
                self.assertEqual(square(i % 40), (i % 40) ** 2)

        threads = [threading.Thread(target=work) for _ in range(6)]
        for t in threads:
            t.start()
        for t in threads:
            t.join()
        self.assertLessEqual(square.cache_info().currsize, 16)
