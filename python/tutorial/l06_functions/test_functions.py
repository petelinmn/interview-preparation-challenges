import unittest

from . import append_to, apply_n, build_url, compose, make_adder, make_counter, total


class AdderTests(unittest.TestCase):
    def test_adder(self):
        add3 = make_adder(3)
        self.assertEqual(add3(4), 7)
        self.assertEqual(add3(-3), 0)
        self.assertEqual(make_adder(-10)(10), 0)

    def test_adders_are_independent(self):
        a, b = make_adder(1), make_adder(100)
        self.assertEqual((a(1), b(1)), (2, 101))


class CounterTests(unittest.TestCase):
    def test_counts(self):
        c = make_counter()
        self.assertEqual([c(), c(), c()], [1, 2, 3])

    def test_independent_state(self):
        a, b = make_counter(), make_counter()
        a()
        a()
        self.assertEqual(b(), 1)
        self.assertEqual(a(), 3)


class ComposeTests(unittest.TestCase):
    def test_order_is_left_to_right(self):
        f = compose(lambda x: x + 1, lambda x: x * 10)
        self.assertEqual(f(4), 50)  # (4 + 1) * 10, а не 4 * 10 + 1
        self.assertEqual(compose(str, len)(12345), 5)

    def test_many_and_none(self):
        self.assertEqual(compose(lambda x: x + 1, lambda x: x + 1, lambda x: x + 1)(0), 3)
        identity = compose()
        self.assertEqual(identity(42), 42)
        self.assertEqual(identity("x"), "x")

    def test_single(self):
        self.assertEqual(compose(abs)(-5), 5)


class TotalTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(total(1, 2, 3), 6)
        self.assertEqual(total(), 0)
        self.assertEqual(total(1, 2, start=10), 13)
        self.assertEqual(total(start=5), 5)
        self.assertEqual(total(0.5, 0.25), 0.75)

    def test_start_is_keyword_only(self):
        self.assertEqual(total(1, 2, 3, 4), 10)  # четвёртое число не должно стать start


class BuildUrlTests(unittest.TestCase):
    def test_full(self):
        self.assertEqual(build_url("http://x.com", "a", "b", page=2, q="hi"), "http://x.com/a/b?page=2&q=hi")

    def test_bare_base(self):
        self.assertEqual(build_url("http://x.com"), "http://x.com")
        self.assertEqual(build_url("http://x.com/"), "http://x.com")

    def test_only_path_or_only_params(self):
        self.assertEqual(build_url("http://x.com", "a"), "http://x.com/a")
        self.assertEqual(build_url("http://x.com", page=1), "http://x.com?page=1")

    def test_slashes_are_normalised(self):
        self.assertEqual(build_url("http://x.com/", "/a/", "/b"), "http://x.com/a/b")

    def test_param_order_and_str(self):
        self.assertEqual(build_url("u", z=1, a=True, m=None), "u?z=1&a=True&m=None")


class AppendToTests(unittest.TestCase):
    def test_fresh_list_each_call(self):
        self.assertEqual(append_to(1), [1])
        self.assertEqual(append_to(2), [2])  # не [1, 2]!

    def test_uses_given_list(self):
        xs = [1]
        result = append_to(2, xs)
        self.assertIs(result, xs)
        self.assertEqual(xs, [1, 2])

    def test_empty_list_is_kept(self):
        empty = []
        self.assertIs(append_to(1, empty), empty)  # пустой список — не «нет значения»
        self.assertEqual(empty, [1])


class ApplyNTests(unittest.TestCase):
    def test_cases(self):
        self.assertEqual(apply_n(lambda v: v * 2, 3, 1), 8)
        self.assertEqual(apply_n(lambda v: v + 1, 0, 5), 5)
        self.assertEqual(apply_n(str.upper, 1, "a"), "A")
        self.assertEqual(apply_n(lambda v: v - 1, 4, 0), -4)


if __name__ == "__main__":
    unittest.main()
