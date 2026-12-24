import unittest

from . import Version, latest, satisfies

V = Version.parse


class ParseTests(unittest.TestCase):
    def test_parse_and_str(self):
        self.assertEqual(str(V("1.2.3")), "1.2.3")
        self.assertEqual(str(V("1.2.3-beta.1")), "1.2.3-beta.1")

    def test_invalid(self):
        for text in ["", "1", "1.2", "1.2.3.4", "01.2.3", "1.2.x", "v1.0.0", "1.2.3-", "1.2.3-a..b", "1.2.3-a b"]:
            with self.subTest(text=text):
                with self.assertRaises(ValueError):
                    V(text)


class OrderingTests(unittest.TestCase):
    def test_numeric_not_lexicographic(self):
        self.assertLess(V("1.9.0"), V("1.10.0"))
        self.assertLess(V("2.0.0"), V("10.0.0"))

    def test_prerelease_is_lower_than_release(self):
        self.assertLess(V("1.0.0-rc.1"), V("1.0.0"))

    def test_prerelease_ordering_from_the_spec(self):
        chain = ["1.0.0-alpha", "1.0.0-alpha.1", "1.0.0-alpha.beta", "1.0.0-beta",
                 "1.0.0-beta.2", "1.0.0-beta.11", "1.0.0-rc.1", "1.0.0"]
        versions = [V(t) for t in chain]
        self.assertEqual(sorted(reversed(versions)), versions)
        for a, b in zip(versions, versions[1:]):
            self.assertLess(a, b)
            self.assertGreater(b, a)

    def test_equality_and_hash(self):
        self.assertEqual(V("1.2.3"), V("1.2.3"))
        self.assertEqual(len({V("1.2.3"), V("1.2.3"), V("1.2.4")}), 2)
        self.assertNotEqual(V("1.2.3"), V("1.2.3-a"))
        self.assertLessEqual(V("1.0.0"), V("1.0.0"))
        self.assertGreaterEqual(V("1.0.1"), V("1.0.0"))

    def test_immutable(self):
        with self.assertRaises(AttributeError):
            V("1.0.0").major = 2


class SatisfiesTests(unittest.TestCase):
    def test_comparison_operators(self):
        self.assertTrue(satisfies(V("1.2.0"), ">=1.2.0"))
        self.assertFalse(satisfies(V("1.2.0"), ">1.2.0"))
        self.assertTrue(satisfies(V("1.4.2"), "==1.4.2"))
        self.assertTrue(satisfies(V("1.9.0"), "<2.0.0"))
        self.assertTrue(satisfies(V("2.0.0"), "<=2.0.0"))

    def test_caret(self):
        self.assertTrue(satisfies(V("1.9.9"), "^1.2.3"))
        self.assertFalse(satisfies(V("2.0.0"), "^1.2.3"))
        self.assertFalse(satisfies(V("1.2.2"), "^1.2.3"))
        self.assertTrue(satisfies(V("0.2.9"), "^0.2.3"))
        self.assertFalse(satisfies(V("0.3.0"), "^0.2.3"))

    def test_tilde(self):
        self.assertTrue(satisfies(V("1.2.9"), "~1.2.3"))
        self.assertFalse(satisfies(V("1.3.0"), "~1.2.3"))

    def test_multiple_constraints(self):
        self.assertTrue(satisfies(V("1.5.0"), ">=1.0.0,<2.0.0"))
        self.assertFalse(satisfies(V("2.0.0"), ">=1.0.0,<2.0.0"))

    def test_invalid_constraint(self):
        for bad in ["", "1.0.0", "=>1.0.0", "~>1.0", ">=abc"]:
            with self.assertRaises(ValueError):
                satisfies(V("1.0.0"), bad)


class LatestTests(unittest.TestCase):
    def setUp(self):
        self.versions = [V(t) for t in ["1.0.0", "1.2.0", "1.10.0", "2.0.0-rc.1", "1.9.0"]]

    def test_latest_ignores_prerelease_by_default(self):
        self.assertEqual(latest(self.versions), V("1.10.0"))

    def test_include_prerelease(self):
        self.assertEqual(latest(self.versions, include_prerelease=True), V("2.0.0-rc.1"))

    def test_with_constraint(self):
        self.assertEqual(latest(self.versions, "<1.10.0"), V("1.9.0"))
        self.assertEqual(latest(self.versions, "^1.0.0"), V("1.10.0"))

    def test_none_when_nothing_matches(self):
        self.assertIsNone(latest(self.versions, ">=3.0.0"))
        self.assertIsNone(latest([]))
