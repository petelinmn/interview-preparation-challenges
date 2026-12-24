import unittest

from . import caesar, initials, is_palindrome, parse_kv, reverse, wrap


class ReverseTests(unittest.TestCase):
    def test_cases(self):
        for s, want in [("abc", "cba"), ("", ""), ("привет", "тевирп"), ("a😀b", "b😀a")]:
            with self.subTest(s=s):
                self.assertEqual(reverse(s), want)


class InitialsTests(unittest.TestCase):
    def test_cases(self):
        cases = [
            ("ivan petrovich sidorov", "IPS"),
            ("  анна  мария ", "АМ"),
            ("single", "S"),
            ("", ""),
            ("   ", ""),
        ]
        for s, want in cases:
            with self.subTest(s=s):
                self.assertEqual(initials(s), want)


class PalindromeTests(unittest.TestCase):
    def test_true(self):
        for s in ["A man, a plan, a canal: Panama", "Шалаш", "", "!!", "x"]:
            with self.subTest(s=s):
                self.assertTrue(is_palindrome(s))

    def test_false(self):
        for s in ["hello", "ab", "Ab c"]:
            with self.subTest(s=s):
                self.assertFalse(is_palindrome(s))

    def test_returns_bool(self):
        self.assertIs(is_palindrome("aa"), True)
        self.assertIs(is_palindrome("ab"), False)


class CaesarTests(unittest.TestCase):
    def test_cases(self):
        cases = [
            (("Hello, World!", 3), "Khoor, Zruog!"),
            (("xyz", 3), "abc"),
            (("abc", 0), "abc"),
            (("abc", 26), "abc"),
            (("abc", -1), "zab"),
            (("abc", 29), "def"),
            (("abc", -27), "zab"),
            (("Привет 123", 5), "Привет 123"),
        ]
        for args, want in cases:
            with self.subTest(args=args):
                self.assertEqual(caesar(*args), want)

    def test_round_trip(self):
        text = "The Quick Brown Fox, 42!"
        for shift in (-30, -1, 0, 5, 13, 100):
            with self.subTest(shift=shift):
                self.assertEqual(caesar(caesar(text, shift), -shift), text)


class ParseKvTests(unittest.TestCase):
    def test_basic(self):
        self.assertEqual(parse_kv("a=1;b=2; c = 3"), [("a", "1"), ("b", "2"), ("c", "3")])

    def test_edge_cases(self):
        self.assertEqual(parse_kv("x=;y"), [("x", "")])
        self.assertEqual(parse_kv(""), [])
        self.assertEqual(parse_kv(";;"), [])
        self.assertEqual(parse_kv("k=a=b"), [("k", "a=b")])
        self.assertEqual(parse_kv("=v"), [("", "v")])


class WrapTests(unittest.TestCase):
    def test_basic(self):
        self.assertEqual(wrap("aaa bb c", 6), ["aaa bb", "c"])
        self.assertEqual(wrap("aaa bb c", 5), ["aaa", "bb c"])

    def test_long_word_stays_whole(self):
        self.assertEqual(wrap("a verylongword b", 4), ["a", "verylongword", "b"])

    def test_whitespace_and_empty(self):
        self.assertEqual(wrap("", 10), [])
        self.assertEqual(wrap("   ", 10), [])
        self.assertEqual(wrap("a   b\n c", 10), ["a b c"])

    def test_every_line_fits_unless_single_word(self):
        text = "the quick brown fox jumps over the lazy dog"
        for width in (5, 8, 12, 20):
            for line in wrap(text, width):
                with self.subTest(width=width, line=line):
                    self.assertTrue(len(line) <= width or " " not in line)
            self.assertEqual(" ".join(wrap(text, width)), text)


if __name__ == "__main__":
    unittest.main()
