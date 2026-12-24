"""Примеры к уроку 6. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l06_functions.test_demo -v
"""
import unittest
from functools import lru_cache, partial, reduce


class Demo(unittest.TestCase):
    def test_defaults_and_keywords(self):
        def greet(name, greeting="Hello", punctuation="!"):
            return f"{greeting}, {name}{punctuation}"

        self.assertEqual(greet("Ann"), "Hello, Ann!")
        self.assertEqual(greet("Ann", "Hi"), "Hi, Ann!")
        self.assertEqual(greet("Ann", punctuation="?"), "Hello, Ann?")
        self.assertEqual(greet(greeting="Yo", name="Bob"), "Yo, Bob!")  # порядок не важен
        with self.assertRaises(TypeError):
            greet()  # нет обязательного аргумента

    def test_args_kwargs(self):
        def f(*args, **kwargs):
            return args, kwargs

        self.assertEqual(f(1, 2, a=3), ((1, 2), {"a": 3}))

        def g(a, b, c):
            return a + b + c

        self.assertEqual(g(*[1, 2, 3]), 6)
        self.assertEqual(g(**{"a": 1, "b": 2, "c": 3}), 6)

        def only_by_name(a, /, b, *, c):
            return (a, b, c)

        self.assertEqual(only_by_name(1, 2, c=3), (1, 2, 3))
        self.assertEqual(only_by_name(1, b=2, c=3), (1, 2, 3))
        with self.assertRaises(TypeError):
            only_by_name(1, 2, 3)  # c — только по имени

    def test_mutable_default_trap(self):
        def bad(item, acc=[]):  # noqa: B006
            acc.append(item)
            return acc

        self.assertEqual(bad(1), [1])
        self.assertEqual(bad(2), [1, 2])  # тот же список!

        def good(item, acc=None):
            acc = [] if acc is None else acc
            acc.append(item)
            return acc

        self.assertEqual(good(1), [1])
        self.assertEqual(good(2), [2])

    def test_arguments_are_object_references(self):
        def mutate(xs):
            xs.append(99)  # меняем тот же объект

        def rebind(xs):
            xs = [0]  # присваивание параметру внешнего не меняет
            return xs

        data = [1]
        mutate(data)
        self.assertEqual(data, [1, 99])
        rebind(data)
        self.assertEqual(data, [1, 99])

    def test_closures_and_nonlocal(self):
        def make_counter():
            count = 0

            def inc():
                nonlocal count  # без этого было бы UnboundLocalError
                count += 1
                return count

            return inc

        a, b = make_counter(), make_counter()
        self.assertEqual((a(), a(), b()), (1, 2, 1))  # у каждого своё состояние

    def test_late_binding(self):
        fs = [lambda: i for i in range(3)]
        self.assertEqual([f() for f in fs], [2, 2, 2])  # все видят последнее i
        fixed = [lambda i=i: i for i in range(3)]
        self.assertEqual([f() for f in fixed], [0, 1, 2])

    def test_functions_are_values(self):
        ops = {"add": lambda a, b: a + b, "mul": lambda a, b: a * b}
        self.assertEqual(ops["mul"](3, 4), 12)
        self.assertEqual(sorted(["bb", "a", "ccc"], key=len, reverse=True), ["ccc", "bb", "a"])
        self.assertEqual(list(map(str.upper, ["a", "b"])), ["A", "B"])
        self.assertEqual(list(filter(None, [0, 1, "", "x"])), [1, "x"])

        def add(a, b):
            """Складывает два числа."""
            return a + b

        self.assertEqual((add.__name__, add.__doc__), ("add", "Складывает два числа."))

    def test_functools(self):
        double = partial(pow, 2)  # pow(2, x)
        self.assertEqual(double(5), 32)
        self.assertEqual(reduce(lambda acc, x: acc * x, [1, 2, 3, 4], 1), 24)

        calls = []

        @lru_cache(maxsize=None)
        def slow_square(x):
            calls.append(x)
            return x * x

        self.assertEqual((slow_square(4), slow_square(4)), (16, 16))
        self.assertEqual(calls, [4])  # вычислено один раз

    def test_returning_multiple_values(self):
        def min_max(xs):
            return min(xs), max(xs)

        lo, hi = min_max([3, 1, 2])
        self.assertEqual((lo, hi), (1, 3))
        self.assertIsNone((lambda: None)())


if __name__ == "__main__":
    unittest.main()
