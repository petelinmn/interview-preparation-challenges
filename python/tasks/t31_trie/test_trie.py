import unittest

from . import Trie


def build(*words):
    trie = Trie()
    for word in words:
        trie.insert(word)
    return trie


class TrieTests(unittest.TestCase):
    def test_contains_and_len(self):
        t = build("car", "card", "care", "dog")
        self.assertEqual(len(t), 4)
        self.assertIn("car", t)
        self.assertIn("CARD", t)
        self.assertNotIn("ca", t)
        self.assertNotIn("cars", t)
        self.assertNotIn("", t)

    def test_duplicate_insert_does_not_grow(self):
        t = build("a", "a", "A")
        self.assertEqual(len(t), 1)

    def test_empty_word(self):
        with self.assertRaises(ValueError):
            Trie().insert("")

    def test_prefix_queries(self):
        t = build("car", "card", "care", "dog")
        self.assertTrue(t.starts_with("ca"))
        self.assertTrue(t.starts_with(""))
        self.assertFalse(t.starts_with("cx"))
        self.assertEqual((t.count_prefix("car"), t.count_prefix("d"), t.count_prefix("z")), (3, 1, 0))
        self.assertEqual(t.count_prefix(""), 4)

    def test_remove(self):
        t = build("car", "card")
        self.assertTrue(t.remove("card"))
        self.assertFalse(t.remove("card"))
        self.assertFalse(t.remove("zzz"))
        self.assertIn("car", t)
        self.assertEqual((len(t), t.count_prefix("car")), (1, 1))
        self.assertTrue(t.remove("car"))
        self.assertFalse(t.starts_with("c"))
        self.assertEqual(len(t), 0)

    def test_remove_prefix_word_keeps_longer_words(self):
        t = build("car", "card")
        t.remove("car")
        self.assertNotIn("car", t)
        self.assertIn("card", t)
        self.assertTrue(t.starts_with("car"))

    def test_suggest_by_weight_then_alphabet(self):
        t = Trie()
        t.insert("apple", 5)
        t.insert("apply", 5)
        t.insert("app", 9)
        t.insert("apt", 1)
        t.insert("banana", 100)
        self.assertEqual(t.suggest("ap", 3), ["app", "apple", "apply"])
        self.assertEqual(t.suggest("ap"), ["app", "apple", "apply", "apt"])
        self.assertEqual(t.suggest("zz"), [])
        self.assertEqual(t.suggest("ap", 0), [])
        self.assertEqual(t.suggest("", 1), ["banana"])

    def test_repeated_insert_adds_weight(self):
        t = Trie()
        t.insert("a")
        t.insert("b")
        t.insert("b")
        self.assertEqual(t.suggest("", 2), ["b", "a"])

    def test_longest_common_prefix(self):
        self.assertEqual(build("flower", "flow", "flight").longest_common_prefix(), "fl")
        self.assertEqual(build("flower", "flowering").longest_common_prefix(), "flower")
        self.assertEqual(build("a", "b").longest_common_prefix(), "")
        self.assertEqual(Trie().longest_common_prefix(), "")

    def test_words_are_sorted_and_lazy(self):
        t = build("b", "ab", "a", "ba")
        gen = t.words()
        self.assertEqual(next(gen), "a")
        self.assertEqual(list(gen), ["ab", "b", "ba"])

    def test_very_long_word_does_not_recurse(self):
        t = Trie()
        word = "a" * 5000
        t.insert(word)
        self.assertIn(word, t)
        self.assertEqual(list(t.words()), [word])
        self.assertTrue(t.remove(word))
        self.assertEqual(len(t), 0)
