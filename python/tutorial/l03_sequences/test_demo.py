"""Примеры к уроку 3. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l03_sequences.test_demo -v
"""
import bisect
import copy
import unittest
from collections import deque


class Demo(unittest.TestCase):
    def test_list_basics(self):
        xs = [3, 1, 2]
        xs.append(5)
        xs.insert(0, 9)
        self.assertEqual(xs, [9, 3, 1, 2, 5])
        self.assertEqual(xs.pop(), 5)
        self.assertEqual(xs.pop(0), 9)
        xs.remove(1)
        self.assertEqual(xs, [3, 2])
        self.assertEqual(len(xs), 2)
        self.assertIn(3, xs)
        xs.extend([7, 8])
        self.assertEqual(xs + [0], [3, 2, 7, 8, 0])
        self.assertEqual(xs.index(7), 2)
        with self.assertRaises(ValueError):
            xs.index(99)

    def test_aliasing_and_copy(self):
        a = [1, 2]
        b = a  # та же ссылка!
        b.append(3)
        self.assertEqual(a, [1, 2, 3])
        c = a.copy()
        c.append(4)
        self.assertEqual(a, [1, 2, 3])

        nested = [[1], [2]]
        shallow = nested.copy()
        shallow[0].append(99)  # вложенный список общий
        self.assertEqual(nested[0], [1, 99])
        deep = copy.deepcopy(nested)
        deep[1].append(5)
        self.assertEqual(nested[1], [2])

    def test_matrix_trap(self):
        bad = [[0] * 2] * 2
        bad[0][0] = 1
        self.assertEqual(bad, [[1, 0], [1, 0]])  # обе строки — один список!
        good = [[0] * 2 for _ in range(2)]
        good[0][0] = 1
        self.assertEqual(good, [[1, 0], [0, 0]])

    def test_slicing(self):
        xs = list(range(10))
        self.assertEqual(xs[2:5], [2, 3, 4])
        self.assertEqual(xs[-3:], [7, 8, 9])
        self.assertEqual(xs[::3], [0, 3, 6, 9])
        self.assertEqual(xs[::-1][:3], [9, 8, 7])
        self.assertEqual(xs[20:30], [])
        ys = xs[:]
        ys[1:3] = [100]  # замена среза другой длиной
        self.assertEqual(ys[:3], [0, 100, 3])
        del ys[::2]
        self.assertEqual(ys[:3], [100, 4, 6])

    def test_unpacking(self):
        first, *rest = [1, 2, 3, 4]
        *init, last = [1, 2, 3, 4]
        a, (b, c) = 1, (2, 3)
        self.assertEqual((first, rest, init, last, a, b, c), (1, [2, 3, 4], [1, 2, 3], 4, 1, 2, 3))
        pairs = [("a", 1), ("b", 2)]
        self.assertEqual([f"{i}{k}{v}" for i, (k, v) in enumerate(pairs)], ["0a1", "1b2"])
        self.assertEqual([*range(3), *"ab"], [0, 1, 2, "a", "b"])

    def test_sorting(self):
        words = ["pear", "fig", "banana", "kiwi"]
        self.assertEqual(sorted(words), ["banana", "fig", "kiwi", "pear"])
        self.assertEqual(sorted(words, key=len), ["fig", "pear", "kiwi", "banana"])  # устойчиво
        self.assertEqual(sorted(words, key=len, reverse=True)[0], "banana")
        people = [("ann", 30), ("bob", 25), ("cid", 30)]
        self.assertEqual(sorted(people, key=lambda p: (-p[1], p[0])), [("ann", 30), ("cid", 30), ("bob", 25)])
        self.assertEqual(words, ["pear", "fig", "banana", "kiwi"])  # sorted не меняет исходный

    def test_tuples(self):
        t = (1, [2])
        t[1].append(3)  # сам кортеж неизменяем, вложенный список — изменяем
        self.assertEqual(t, (1, [2, 3]))
        self.assertEqual({(1, 2): "a"}[(1, 2)], "a")  # кортеж можно использовать как ключ
        self.assertEqual(type((1,)), tuple)
        self.assertEqual(type((1)), int)

    def test_bisect_and_deque(self):
        xs = [10, 20, 30]
        bisect.insort(xs, 25)
        self.assertEqual(xs, [10, 20, 25, 30])
        self.assertEqual(bisect.bisect_left(xs, 25), 2)
        self.assertEqual(bisect.bisect_right([1, 2, 2, 3], 2), 3)
        q = deque([1, 2, 3])
        q.appendleft(0)  # O(1), в отличие от list.insert(0, x)
        self.assertEqual(q.popleft(), 0)

    def test_zip_enumerate_reversed(self):
        self.assertEqual(list(zip([1, 2, 3], "ab")), [(1, "a"), (2, "b")])  # по короткому
        self.assertEqual(list(enumerate("ab", start=1)), [(1, "a"), (2, "b")])
        self.assertEqual(list(reversed([1, 2, 3])), [3, 2, 1])
        self.assertEqual(sum([1, 2, 3]), 6)
        self.assertEqual((min([4, 2, 8]), max([4, 2, 8])), (2, 8))
        self.assertTrue(all([1, 2]) and any([0, 1]))


if __name__ == "__main__":
    unittest.main()
