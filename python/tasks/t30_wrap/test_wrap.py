import unittest

from . import center, justify, truncate_words, wrap


class WrapTests(unittest.TestCase):
    def test_greedy(self):
        self.assertEqual(wrap("the quick brown fox jumps", 10), ["the quick", "brown fox", "jumps"])

    def test_whitespace_is_normalized(self):
        self.assertEqual(wrap("  a \n\t b   c ", 3), ["a b", "c"])

    def test_exact_fit_and_empty(self):
        self.assertEqual(wrap("abc def", 7), ["abc def"])
        self.assertEqual(wrap("", 5), [])
        self.assertEqual(wrap("   ", 5), [])

    def test_long_words_are_split(self):
        self.assertEqual(wrap("abcdefghij kl", 4), ["abcd", "efgh", "ij", "kl"])
        self.assertEqual(wrap("x abcdefgh", 4), ["x", "abcd", "efgh"])

    def test_every_line_fits(self):
        text = "lorem ipsum dolor sit amet consectetur adipiscing elit " * 5
        for width in range(1, 40):
            for line in wrap(text, width):
                self.assertLessEqual(len(line), width)

    def test_cyrillic(self):
        self.assertEqual(wrap("привет мир как дела", 10), ["привет мир", "как дела"])

    def test_invalid_width(self):
        with self.assertRaises(ValueError):
            wrap("a", 0)


class JustifyTests(unittest.TestCase):
    def test_distributes_spaces_left_first(self):
        self.assertEqual(
            justify("This is an example of text justification.", 16),
            ["This    is    an", "example  of text", "justification."],
        )

    def test_single_word_line_is_padded_right(self):
        self.assertEqual(justify("a bbbbbbbbbbbb c", 6), ["a     ", "bbbbbb", "bbbbbb", "c"])

    def test_last_line_left_aligned_without_padding(self):
        lines = justify("aaa bbb cc", 7)
        self.assertEqual(lines, ["aaa bbb", "cc"])

    def test_all_but_last_are_full_width(self):
        lines = justify("the quick brown fox jumps over the lazy dog again and again", 17)
        for line in lines[:-1]:
            self.assertEqual(len(line), 17)

    def test_empty(self):
        self.assertEqual(justify("", 10), [])


class CenterTests(unittest.TestCase):
    def test_center(self):
        self.assertEqual(center(["ab", "abc", ""], 7), ["  ab   ", "  abc  ", "       "])

    def test_line_longer_than_width_is_kept(self):
        self.assertEqual(center(["abcdef"], 3), ["abcdef"])


class TruncateTests(unittest.TestCase):
    def test_fits(self):
        self.assertEqual(truncate_words("short  text", 20), "short text")

    def test_cuts_at_word_boundary(self):
        self.assertEqual(truncate_words("hello wonderful world", 15), "hello...")
        self.assertEqual(truncate_words("hello wonderful world", 19), "hello wonderful...")

    def test_cut_exactly_before_a_space(self):
        self.assertEqual(truncate_words("abc defgh ij", 9), "abc...")
        self.assertEqual(truncate_words("abc def ghijkl", 10), "abc def...")

    def test_first_word_too_long(self):
        self.assertEqual(truncate_words("extraordinary thing", 8), "extra...")

    def test_custom_suffix_and_validation(self):
        self.assertEqual(truncate_words("one two three four", 12, suffix="…"), "one two…")
        with self.assertRaises(ValueError):
            truncate_words("abc", 2)

    def test_result_never_exceeds_width(self):
        text = "alpha beta gamma delta epsilon zeta"
        for width in range(3, 40):
            self.assertLessEqual(len(truncate_words(text, width)), width)
