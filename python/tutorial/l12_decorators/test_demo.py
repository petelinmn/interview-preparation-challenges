"""Примеры к уроку 12. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l12_decorators.test_demo -v
"""
import functools
import unittest
from contextlib import ExitStack, contextmanager, suppress


def shout(fn):
    @functools.wraps(fn)
    def wrapper(*args, **kwargs):
        return fn(*args, **kwargs).upper()

    return wrapper


def repeat(times):
    def decorator(fn):
        @functools.wraps(fn)
        def wrapper(*args, **kwargs):
            return [fn(*args, **kwargs) for _ in range(times)]

        return wrapper

    return decorator


class Demo(unittest.TestCase):
    def test_decorator_basics(self):
        @shout
        def greet(name):
            """Приветствие."""
            return f"hello, {name}"

        self.assertEqual(greet("ann"), "HELLO, ANN")
        self.assertEqual((greet.__name__, greet.__doc__), ("greet", "Приветствие."))  # благодаря wraps

        def plain(fn):
            def wrapper(*a, **k):
                return fn(*a, **k)

            return wrapper

        @plain
        def f():
            """doc"""

        self.assertEqual(f.__name__, "wrapper")  # без functools.wraps имя потеряно

    def test_decorator_with_arguments(self):
        @repeat(3)
        def hi():
            return "hi"

        self.assertEqual(hi(), ["hi", "hi", "hi"])
        # то же без синтаксиса @:
        def hello():
            return "hello"

        self.assertEqual(repeat(2)(hello)(), ["hello", "hello"])

    def test_stacking_order(self):
        order = []

        def tag(name):
            def decorator(fn):
                def wrapper():
                    order.append(name)
                    return fn()

                return wrapper

            return decorator

        @tag("outer")
        @tag("inner")
        def f():
            return "done"

        self.assertEqual(f(), "done")
        self.assertEqual(order, ["outer", "inner"])  # снизу вверх оборачиваем, сверху вниз вызываем

    def test_decorating_methods_and_state(self):
        def counted(fn):
            @functools.wraps(fn)
            def wrapper(*args, **kwargs):
                wrapper.calls += 1
                return fn(*args, **kwargs)

            wrapper.calls = 0
            return wrapper

        class Service:
            @counted
            def run(self, x):  # self приходит в *args
                return x * 2

        s = Service()
        self.assertEqual((s.run(1), s.run(2)), (2, 4))
        self.assertEqual(Service.run.calls, 2)

    def test_cached_property_and_cache(self):
        calls = []

        class Report:
            @functools.cached_property
            def data(self):
                calls.append(1)
                return [1, 2, 3]

        r = Report()
        self.assertEqual((r.data, r.data), ([1, 2, 3], [1, 2, 3]))
        self.assertEqual(len(calls), 1)

        @functools.cache
        def fib(n):
            return n if n < 2 else fib(n - 1) + fib(n - 2)

        self.assertEqual(fib(80), 23416728348467685)

    def test_class_based_context_manager(self):
        class Tracker:
            def __init__(self, log):
                self.log = log

            def __enter__(self):
                self.log.append("enter")
                return self

            def __exit__(self, exc_type, exc, tb):
                self.log.append(f"exit:{exc_type.__name__ if exc_type else None}")
                return exc_type is KeyError  # True подавляет исключение

        log = []
        with Tracker(log) as t:
            self.assertIsInstance(t, Tracker)
        with Tracker(log):
            raise KeyError("swallowed")
        with self.assertRaises(ValueError):
            with Tracker(log):
                raise ValueError("not swallowed")
        self.assertEqual(log, ["enter", "exit:None", "enter", "exit:KeyError", "enter", "exit:ValueError"])

    def test_contextmanager_decorator(self):
        log = []

        @contextmanager
        def opened(name):
            log.append(f"open {name}")
            try:
                yield name.upper()  # значение для `as`
            finally:
                log.append(f"close {name}")

        with opened("a") as value:
            self.assertEqual(value, "A")
        with self.assertRaises(RuntimeError):
            with opened("b"):
                raise RuntimeError
        self.assertEqual(log, ["open a", "close a", "open b", "close b"])  # finally сработал

    def test_suppress_and_exitstack(self):
        with suppress(KeyError):
            {}["missing"]
        log = []

        @contextmanager
        def res(n):
            log.append(f"+{n}")
            yield n
            log.append(f"-{n}")

        with ExitStack() as stack:
            values = [stack.enter_context(res(i)) for i in range(3)]
        self.assertEqual(values, [0, 1, 2])
        self.assertEqual(log, ["+0", "+1", "+2", "-2", "-1", "-0"])  # закрывается в обратном порядке

    def test_files_close_with_with(self):
        import io

        with io.StringIO("x") as f:
            self.assertFalse(f.closed)
        self.assertTrue(f.closed)

    def test_multiple_managers_in_one_with(self):
        log = []

        @contextmanager
        def m(n):
            log.append(f"in{n}")
            yield
            log.append(f"out{n}")

        with m(1), m(2):
            pass
        self.assertEqual(log, ["in1", "in2", "out2", "out1"])


if __name__ == "__main__":
    unittest.main()
