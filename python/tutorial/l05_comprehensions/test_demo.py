"""Примеры к уроку 5. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l05_comprehensions.test_demo -v
"""
import unittest
from itertools import groupby


class Demo(unittest.TestCase):
    def test_four_kinds(self):
        xs = [1, 2, 3, 4]
        self.assertEqual([x * x for x in xs if x % 2 == 0], [4, 16])
        self.assertEqual({x % 3 for x in xs}, {0, 1, 2})
        self.assertEqual({x: x * x for x in xs}, {1: 1, 2: 4, 3: 9, 4: 16})
        gen = (x * x for x in xs)
        self.assertEqual(next(gen), 1)  # лениво
        self.assertEqual(list(gen), [4, 9, 16])  # остаток
        self.assertEqual(list(gen), [])  # генератор одноразовый

    def test_conditional_value_goes_before_for(self):
        self.assertEqual(["even" if x % 2 == 0 else "odd" for x in range(3)], ["even", "odd", "even"])

    def test_nested_loops(self):
        self.assertEqual([(x, y) for x in range(3) for y in range(x)], [(1, 0), (2, 0), (2, 1)])
        matrix = [[1, 2], [3, 4]]
        self.assertEqual([v for row in matrix for v in row], [1, 2, 3, 4])  # SelectMany
        self.assertEqual([[v * 2 for v in row] for row in matrix], [[2, 4], [6, 8]])

    def test_generators_in_aggregates(self):
        self.assertEqual(sum(x * x for x in range(5)), 30)
        self.assertTrue(any(x > 3 for x in range(5)))
        self.assertTrue(all(x >= 0 for x in range(5)))
        self.assertEqual(max(["a", "ccc", "bb"], key=len), "ccc")
        self.assertEqual(next((x for x in range(10) if x * x > 20), None), 5)  # First
        self.assertIsNone(next((x for x in range(3) if x > 10), None))  # FirstOrDefault

    def test_zip_enumerate(self):
        self.assertEqual([a + b for a, b in zip([1, 2], [10, 20])], [11, 22])
        self.assertEqual({i: c for i, c in enumerate("ab")}, {0: "a", 1: "b"})
        self.assertEqual(list(zip(*[(1, "a"), (2, "b")])), [(1, 2), ("a", "b")])  # «развернуть» zip

    def test_walrus(self):
        calls = []

        def f(x):
            calls.append(x)
            return x - 2

        out = [y for x in range(5) if (y := f(x)) > 0]
        self.assertEqual(out, [1, 2])
        self.assertEqual(len(calls), 5)  # f вызвана по одному разу на элемент

    def test_scope_does_not_leak(self):
        _ = [i for i in range(3)]
        with self.assertRaises(NameError):
            i  # noqa: B018

    def test_groupby_needs_sorted_input(self):
        data = ["bb", "a", "cc", "d"]
        grouped = {k: list(g) for k, g in groupby(sorted(data, key=len), key=len)}
        self.assertEqual(grouped, {1: ["a", "d"], 2: ["bb", "cc"]})
        # без сортировки groupby разбивает по соседним группам
        self.assertEqual([k for k, _ in groupby(data, key=len)], [2, 1, 2, 1])


if __name__ == "__main__":
    unittest.main()
