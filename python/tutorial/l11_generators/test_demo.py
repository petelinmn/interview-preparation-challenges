"""Примеры к уроку 11. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l11_generators.test_demo -v
"""
import itertools
import unittest


def countdown(n):
    while n > 0:
        yield n
        n -= 1


class Demo(unittest.TestCase):
    def test_iteration_protocol_by_hand(self):
        it = iter([10, 20])
        self.assertEqual(next(it), 10)
        self.assertEqual(next(it), 20)
        with self.assertRaises(StopIteration):
            next(it)
        self.assertEqual(next(iter([]), "default"), "default")  # next с запасным значением

    def test_generator_is_lazy(self):
        log = []

        def noisy():
            log.append("start")
            yield 1
            log.append("middle")
            yield 2
            log.append("end")

        gen = noisy()
        self.assertEqual(log, [])  # тело ещё не выполнялось
        self.assertEqual(next(gen), 1)
        self.assertEqual(log, ["start"])
        self.assertEqual(list(gen), [2])
        self.assertEqual(log, ["start", "middle", "end"])

    def test_generator_is_single_use(self):
        gen = countdown(3)
        self.assertEqual(list(gen), [3, 2, 1])
        self.assertEqual(list(gen), [])  # уже исчерпан
        self.assertEqual(list(countdown(3)), [3, 2, 1])  # новый генератор

    def test_validation_inside_generator_is_lazy(self):
        def bad(n):
            if n < 0:
                raise ValueError("negative")
            yield n

        gen = bad(-1)  # исключения пока нет!
        with self.assertRaises(ValueError):
            next(gen)

        def eager(n):
            if n < 0:
                raise ValueError("negative")  # проверка сразу при вызове

            def gen():
                yield n

            return gen()

        with self.assertRaises(ValueError):
            eager(-1)

    def test_yield_from_and_return(self):
        def inner():
            yield 1
            yield 2
            return "done"

        def outer():
            result = yield from inner()  # значение return вложенного
            yield result

        self.assertEqual(list(outer()), [1, 2, "done"])

        def early(xs):
            for x in xs:
                if x < 0:
                    return  # аналог yield break
                yield x

        self.assertEqual(list(early([1, 2, -1, 3])), [1, 2])

    def test_infinite_and_itertools(self):
        self.assertEqual(list(itertools.islice(itertools.count(5, 5), 3)), [5, 10, 15])
        self.assertEqual(list(itertools.islice(itertools.cycle("ab"), 5)), ["a", "b", "a", "b", "a"])
        self.assertEqual(list(itertools.chain([1], (2, 3))), [1, 2, 3])
        self.assertEqual(list(itertools.accumulate([1, 2, 3, 4])), [1, 3, 6, 10])
        self.assertEqual(list(itertools.takewhile(lambda x: x < 3, [1, 2, 3, 1])), [1, 2])
        self.assertEqual(list(itertools.combinations("abc", 2)), [("a", "b"), ("a", "c"), ("b", "c")])
        self.assertEqual(len(list(itertools.permutations([1, 2, 3]))), 6)
        self.assertEqual(list(itertools.product("ab", [1, 2]))[:2], [("a", 1), ("a", 2)])
        self.assertEqual(list(itertools.zip_longest([1, 2], "a", fillvalue="-")), [(1, "a"), (2, "-")])

    def test_class_based_iterator_and_iterable(self):
        class Range3:
            """Итерируемый объект: каждый for получает новый итератор."""

            def __iter__(self):
                yield from (1, 2, 3)

        r = Range3()
        self.assertEqual(list(r), [1, 2, 3])
        self.assertEqual(list(r), [1, 2, 3])  # повторный обход работает

    def test_consumers_of_iterators(self):
        self.assertEqual(sum(x for x in range(5)), 10)
        self.assertEqual(max(iter([3, 9, 2])), 9)
        self.assertEqual(sorted(countdown(3)), [1, 2, 3])
        self.assertEqual(list(zip(countdown(3), "abc")), [(3, "a"), (2, "b"), (1, "c")])
        self.assertEqual(dict(enumerate(countdown(2))), {0: 2, 1: 1})
        a, b, c = countdown(3)  # распаковка потребляет итератор
        self.assertEqual((a, b, c), (3, 2, 1))

    def test_send_makes_a_coroutine(self):
        def accumulator():
            total = 0
            while True:
                value = yield total
                total += value

        acc = accumulator()
        next(acc)  # запуск до первого yield
        self.assertEqual(acc.send(5), 5)
        self.assertEqual(acc.send(10), 15)
        acc.close()

    def test_file_like_lazy_reading(self):
        import io

        f = io.StringIO("a\nb\nc\n")
        self.assertEqual(next(f), "a\n")  # строка за строкой, без загрузки всего файла
        self.assertEqual([line.strip() for line in f], ["b", "c"])


if __name__ == "__main__":
    unittest.main()
