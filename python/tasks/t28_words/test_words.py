import unittest

from . import from_roman, ordinal, to_roman, to_words


class RomanTests(unittest.TestCase):
    def test_known_values(self):
        cases = {1: "I", 4: "IV", 9: "IX", 14: "XIV", 40: "XL", 90: "XC", 400: "CD", 1994: "MCMXCIV",
                 2024: "MMXXIV", 3999: "MMMCMXCIX"}
        for n, text in cases.items():
            with self.subTest(n=n):
                self.assertEqual(to_roman(n), text)
                self.assertEqual(from_roman(text), n)

    def test_round_trip_everything(self):
        for n in range(1, 4000):
            self.assertEqual(from_roman(to_roman(n)), n)

    def test_out_of_range(self):
        for bad in [0, -1, 4000, True, 1.5]:
            with self.assertRaises(ValueError):
                to_roman(bad)

    def test_non_canonical_or_garbage(self):
        for bad in ["", "IIII", "IC", "VX", "XXXX", "IIX", "mcm", "ABC", "MMMM", "VV", "IL"]:
            with self.subTest(text=bad):
                with self.assertRaises(ValueError):
                    from_roman(bad)


class WordsTests(unittest.TestCase):
    def test_values(self):
        cases = {
            0: "zero", 7: "seven", 13: "thirteen", 20: "twenty", 21: "twenty-one", 99: "ninety-nine",
            100: "one hundred", 105: "one hundred five", 999: "nine hundred ninety-nine",
            1000: "one thousand", 1234: "one thousand two hundred thirty-four",
            1_000_000: "one million", 1_000_001: "one million one",
            12_345_678: "twelve million three hundred forty-five thousand six hundred seventy-eight",
            2_000_000_000: "two billion", 999_999_999_999:
            "nine hundred ninety-nine billion nine hundred ninety-nine million nine hundred ninety-nine thousand nine hundred ninety-nine",
            -5: "minus five", -1000: "minus one thousand",
        }
        for n, text in cases.items():
            with self.subTest(n=n):
                self.assertEqual(to_words(n), text)

    def test_errors(self):
        with self.assertRaises(ValueError):
            to_words(10**12)
        with self.assertRaises(ValueError):
            to_words(-10**12)
        for bad in [True, 1.0, "5", None]:
            with self.assertRaises(TypeError):
                to_words(bad)

    def test_no_double_spaces_for_empty_groups(self):
        self.assertEqual(to_words(1_000_000_000), "one billion")
        self.assertEqual(to_words(1_000_005), "one million five")


class OrdinalTests(unittest.TestCase):
    def test_suffixes(self):
        cases = {0: "0th", 1: "1st", 2: "2nd", 3: "3rd", 4: "4th", 11: "11th", 12: "12th", 13: "13th",
                 21: "21st", 22: "22nd", 23: "23rd", 101: "101st", 111: "111th", 112: "112th", 1003: "1003rd"}
        for n, text in cases.items():
            with self.subTest(n=n):
                self.assertEqual(ordinal(n), text)

    def test_negative(self):
        with self.assertRaises(ValueError):
            ordinal(-1)
