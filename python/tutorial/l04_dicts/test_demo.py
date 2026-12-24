"""Примеры к уроку 4. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l04_dicts.test_demo -v
"""
import unittest
from collections import Counter, defaultdict


class Demo(unittest.TestCase):
    def test_basic_ops(self):
        d = {"a": 1, "b": 2}
        d["c"] = 3
        d["a"] = 10  # перезапись
        self.assertEqual(d, {"a": 10, "b": 2, "c": 3})
        self.assertEqual(d.get("zzz"), None)
        self.assertEqual(d.get("zzz", 0), 0)
        self.assertIn("b", d)
        with self.assertRaises(KeyError):
            d["zzz"]
        self.assertEqual(d.pop("b"), 2)
        self.assertEqual(d.pop("b", None), None)
        del d["c"]
        self.assertEqual(list(d.items()), [("a", 10)])

    def test_insertion_order_and_views(self):
        d = {}
        d["z"] = 1
        d["a"] = 2
        d["z"] = 3  # порядок не меняется
        self.assertEqual(list(d), ["z", "a"])
        self.assertEqual(list(d.values()), [3, 2])
        self.assertEqual(sorted(d), ["a", "z"])
        self.assertEqual(sorted(d.items(), key=lambda kv: kv[1]), [("a", 2), ("z", 3)])

    def test_merge_and_construct(self):
        a = {"x": 1, "y": 2}
        b = {"y": 20, "z": 30}
        self.assertEqual(a | b, {"x": 1, "y": 20, "z": 30})  # правый выигрывает
        self.assertEqual({**b, **a}, {"y": 2, "z": 30, "x": 1})
        self.assertEqual(dict([("k", 1)]), {"k": 1})
        self.assertEqual(dict.fromkeys("ab", 0), {"a": 0, "b": 0})
        self.assertEqual(dict(zip("ab", [1, 2])), {"a": 1, "b": 2})

    def test_setdefault_and_defaultdict(self):
        groups = {}
        for w in ["a", "bb", "c"]:
            groups.setdefault(len(w), []).append(w)
        self.assertEqual(groups, {1: ["a", "c"], 2: ["bb"]})

        dd = defaultdict(list)
        dd["x"].append(1)  # ключа не было, создан пустой список
        self.assertEqual(dd["x"], [1])
        self.assertEqual(dd["never"], [])  # обращение тоже создаёт ключ!
        self.assertIn("never", dd)

    def test_counter(self):
        c = Counter("mississippi")
        self.assertEqual(c["s"], 4)
        self.assertEqual(c["zzz"], 0)  # нет исключения
        self.assertEqual(c.most_common(2), [("i", 4), ("s", 4)])
        self.assertEqual(Counter("aab") + Counter("bc"), Counter("aabbc"))

    def test_mutation_during_iteration(self):
        d = {1: "a", 2: "b"}
        with self.assertRaises(RuntimeError):
            for k in d:
                d[k + 10] = "new"
        for k in list(d):  # итерация по копии ключей безопасна
            if k < 10:
                del d[k]
        self.assertEqual(d, {11: "new"})

    def test_hashability(self):
        self.assertEqual({(1, 2): "pair"}[(1, 2)], "pair")
        with self.assertRaises(TypeError):
            {[1, 2]: "list"}
        with self.assertRaises(TypeError):
            hash((1, [2]))
        self.assertEqual({1: "a", 1.0: "b", True: "c"}, {1: "c"})  # 1 == 1.0 == True

    def test_sets(self):
        a, b = {1, 2, 3}, {3, 4}
        self.assertEqual(a & b, {3})
        self.assertEqual(a | b, {1, 2, 3, 4})
        self.assertEqual(a - b, {1, 2})
        self.assertEqual(a ^ b, {1, 2, 4})
        self.assertTrue({1} <= a)
        self.assertEqual(type({}), dict)  # пустое множество — set()
        self.assertEqual(type(set()), set)
        self.assertEqual(list(dict.fromkeys([3, 1, 3, 2, 1])), [3, 1, 2])  # дедуп с порядком
        s = set()
        s.add(1)
        s.discard(99)  # нет ошибки, в отличие от remove
        with self.assertRaises(KeyError):
            s.remove(99)
        self.assertEqual(frozenset([1, 2]), frozenset([2, 1]))

    def test_dict_comprehension(self):
        sq = {n: n * n for n in range(4)}
        self.assertEqual(sq, {0: 0, 1: 1, 2: 4, 3: 9})
        inverted = {v: k for k, v in sq.items()}
        self.assertEqual(inverted[4], 2)


if __name__ == "__main__":
    unittest.main()
