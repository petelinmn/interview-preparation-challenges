import unittest

from . import group_anagrams, top_words


class GroupAnagramsTests(unittest.TestCase):
    def test_groups_in_first_seen_order(self):
        words = ["listen", "google", "silent", "gogole", "enlist", "cat"]
        self.assertEqual(
            group_anagrams(words),
            [["listen", "silent", "enlist"], ["google", "gogole"], ["cat"]],
        )

    def test_case_insensitive_but_keeps_original_case(self):
        self.assertEqual(group_anagrams(["Tea", "EAT", "ate"]), [["Tea", "EAT", "ate"]])

    def test_empty_and_duplicates(self):
        self.assertEqual(group_anagrams([]), [])
        self.assertEqual(group_anagrams(["a", "a"]), [["a", "a"]])

    def test_different_lengths_are_not_anagrams(self):
        self.assertEqual(group_anagrams(["ab", "abb"]), [["ab"], ["abb"]])


class TopWordsTests(unittest.TestCase):
    def test_basic(self):
        self.assertEqual(top_words("a b a c b a", 2), [("a", 3), ("b", 2)])

    def test_case_and_punctuation(self):
        self.assertEqual(top_words("Hello, world! HELLO... (World) hello", 5), [("hello", 3), ("world", 2)])

    def test_cyrillic_and_digits(self):
        self.assertEqual(top_words("Привет мир, привет! v2 v2 v2", 3), [("v2", 3), ("привет", 2), ("мир", 1)])

    def test_underscore_separates_words(self):
        self.assertEqual(top_words("snake_case snake_case", 5), [("case", 2), ("snake", 2)])

    def test_ties_are_sorted_alphabetically(self):
        self.assertEqual(top_words("pear apple mango banana", 3), [("apple", 1), ("banana", 1), ("mango", 1)])

    def test_edge_cases(self):
        self.assertEqual(top_words("a b", 0), [])
        self.assertEqual(top_words("a b", -1), [])
        self.assertEqual(top_words("!!! ...", 3), [])
        self.assertEqual(len(top_words("a b c", 100)), 3)
