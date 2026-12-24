"""Примеры к уроку 14. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l14_stdlib.test_demo -v
"""
import heapq
import operator
import random
import statistics
import unittest
from collections import Counter, OrderedDict, defaultdict, deque, namedtuple
from functools import cmp_to_key, reduce


class Demo(unittest.TestCase):
    def test_deque(self):
        d = deque([1, 2, 3])
        d.appendleft(0)
        d.append(4)
        self.assertEqual((d.popleft(), d.pop()), (0, 4))
        d.rotate(1)
        self.assertEqual(list(d), [3, 1, 2])
        window = deque(maxlen=3)
        for x in range(5):
            window.append(x)  # старые элементы выталкиваются сами
        self.assertEqual(list(window), [2, 3, 4])

    def test_heapq(self):
        h = []
        for x in [5, 1, 4, 2]:
            heapq.heappush(h, x)
        self.assertEqual([heapq.heappop(h) for _ in range(4)], [1, 2, 4, 5])
        self.assertEqual(heapq.nsmallest(2, [5, 1, 4, 2]), [1, 2])
        self.assertEqual(heapq.nlargest(2, [5, 1, 4, 2]), [5, 4])
        self.assertEqual(list(heapq.merge([1, 4], [2, 3], [0])), [0, 1, 2, 3, 4])
        # макс-куча и приоритеты с кортежами
        tasks = []
        heapq.heappush(tasks, (-2, "low-first-in"))
        heapq.heappush(tasks, (-9, "urgent"))
        self.assertEqual(heapq.heappop(tasks)[1], "urgent")
        words = ["pear", "fig", "banana"]
        self.assertEqual(heapq.nsmallest(1, words, key=len), ["fig"])

    def test_counter_ties_keep_first_seen_order(self):
        c = Counter("bbaacc")
        self.assertEqual(c.most_common(), [("b", 2), ("a", 2), ("c", 2)])  # не алфавитный!
        self.assertEqual(sorted(c.items(), key=lambda kv: (-kv[1], kv[0])), [("a", 2), ("b", 2), ("c", 2)])
        c.update("aaa")
        self.assertEqual(c["a"], 5)
        self.assertEqual((Counter("aab") - Counter("a"))["a"], 1)
        self.assertEqual(sum(c.values()), 9)

    def test_defaultdict_and_namedtuple(self):
        d = defaultdict(int)
        for ch in "abca":
            d[ch] += 1
        self.assertEqual(dict(d), {"a": 2, "b": 1, "c": 1})
        Point = namedtuple("Point", ["x", "y"])
        p = Point(1, 2)
        self.assertEqual((p.x, p[1], p._asdict()), (1, 2, {"x": 1, "y": 2}))

    def test_ordered_dict_as_lru(self):
        od = OrderedDict(a=1, b=2, c=3)
        od.move_to_end("a")
        self.assertEqual(list(od), ["b", "c", "a"])
        self.assertEqual(od.popitem(last=False), ("b", 2))  # вытолкнуть самый старый

    def test_sorting_helpers(self):
        people = [("ann", 30), ("bob", 25)]
        self.assertEqual(sorted(people, key=operator.itemgetter(1)), [("bob", 25), ("ann", 30)])

        def by_len_then_alpha(a, b):
            return (len(a) - len(b)) or (-1 if a < b else 1 if a > b else 0)

        self.assertEqual(sorted(["bb", "a", "ab"], key=cmp_to_key(by_len_then_alpha)), ["a", "ab", "bb"])
        self.assertEqual(reduce(operator.mul, [1, 2, 3, 4]), 24)

    def test_statistics_and_math(self):
        import math

        self.assertEqual(statistics.mean([1, 2, 3, 4]), 2.5)
        self.assertEqual(statistics.median([3, 1, 2]), 2)
        self.assertEqual(statistics.median([1, 2, 3, 4]), 2.5)
        self.assertEqual(statistics.mode([1, 2, 2, 3]), 2)
        self.assertAlmostEqual(statistics.stdev([2, 4, 4, 4, 5, 5, 7, 9]), 2.138, places=3)
        with self.assertRaises(statistics.StatisticsError):
            statistics.mean([])
        self.assertEqual((math.gcd(12, 18), math.isqrt(17), math.factorial(5)), (6, 4, 120))
        self.assertTrue(math.isclose(0.1 + 0.2, 0.3))
        self.assertEqual(math.ceil(2.1), 3)

    def test_random_with_seed_is_reproducible(self):
        a = random.Random(42)
        b = random.Random(42)
        self.assertEqual([a.randint(1, 100) for _ in range(3)], [b.randint(1, 100) for _ in range(3)])
        xs = list(range(10))
        random.Random(1).shuffle(xs)
        self.assertEqual(sorted(xs), list(range(10)))
        self.assertEqual(len(random.Random(0).sample(range(100), 5)), 5)


if __name__ == "__main__":
    unittest.main()
