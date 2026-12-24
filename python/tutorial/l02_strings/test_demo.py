"""Примеры к уроку 2. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l02_strings.test_demo -v
"""
import unittest


class Demo(unittest.TestCase):
    def test_unicode_and_bytes(self):
        s = "привет"
        self.assertEqual(len(s), 6)  # символы, а не байты
        self.assertEqual(len(s.encode("utf-8")), 12)
        self.assertEqual(len("😀"), 1)
        self.assertEqual(ord("a"), 97)
        self.assertEqual(chr(1103), "я")
        self.assertEqual(b"abc".decode("ascii"), "abc")

    def test_indexing_and_slicing(self):
        s = "abcdef"
        self.assertEqual(s[0], "a")
        self.assertEqual(s[-1], "f")
        self.assertEqual(s[1:4], "bcd")
        self.assertEqual(s[:2], "ab")
        self.assertEqual(s[-2:], "ef")
        self.assertEqual(s[::2], "ace")
        self.assertEqual(s[::-1], "fedcba")
        self.assertEqual(s[10:20], "")  # выход за границы среза не ошибка
        with self.assertRaises(IndexError):
            s[10]
        with self.assertRaises(TypeError):
            s[0] = "x"  # строки неизменяемы

    def test_split_join_strip(self):
        self.assertEqual("a,b,,c".split(","), ["a", "b", "", "c"])
        self.assertEqual("  a  b\tc ".split(), ["a", "b", "c"])  # без аргумента: любые пробелы
        self.assertEqual("a=b=c".partition("="), ("a", "=", "b=c"))
        self.assertEqual("nokey".partition("="), ("nokey", "", ""))
        self.assertEqual("-".join(["x", "y", "z"]), "x-y-z")
        self.assertEqual("  hi\n".strip(), "hi")
        self.assertEqual("xxhixx".strip("x"), "hi")
        with self.assertRaises(TypeError):
            ",".join([1, 2])  # элементы должны быть str
        self.assertEqual(",".join(map(str, [1, 2])), "1,2")

    def test_search_and_predicates(self):
        s = "Hello, World"
        self.assertTrue("World" in s)
        self.assertEqual(s.find("zzz"), -1)
        with self.assertRaises(ValueError):
            s.index("zzz")
        self.assertEqual(s.count("l"), 3)
        self.assertTrue(s.startswith(("Hi", "He")))
        self.assertTrue("123".isdigit() and "abc".isalpha())
        self.assertEqual("v1.2".removeprefix("v"), "1.2")
        self.assertEqual("a-b".replace("-", "+"), "a+b")

    def test_case_handling(self):
        self.assertEqual("MiXeD".lower(), "mixed")
        self.assertEqual("hello world".title(), "Hello World")
        self.assertEqual("ß".upper(), "SS")
        self.assertEqual("Straße".casefold(), "strasse")
        self.assertEqual("5".zfill(3), "005")

    def test_formatting(self):
        self.assertEqual(f"{3.14159:.2f}", "3.14")
        self.assertEqual(f"{42:05d}", "00042")
        self.assertEqual(f"{255:#x}", "0xff")
        self.assertEqual(f"{0.256:.1%}", "25.6%")
        self.assertEqual("{} + {}".format(1, 2), "1 + 2")
        self.assertEqual("{b}{a}".format(a="x", b="y"), "yx")
        self.assertEqual("ab".center(6, "*"), "**ab**")

    def test_building_strings(self):
        parts = []
        for i in range(5):
            parts.append(str(i))
        self.assertEqual("".join(parts), "01234")  # быстрее, чем s += ...
        self.assertEqual("ab" * 3, "ababab")

    def test_raw_strings_and_multiline(self):
        self.assertEqual(len(r"\d+"), 3)  # обратная косая сохраняется
        self.assertEqual(len("\n"), 1)
        text = """line1
line2"""
        self.assertEqual(text.splitlines(), ["line1", "line2"])

    def test_iteration_and_counter(self):
        from collections import Counter

        counts = Counter("hello")
        self.assertEqual(counts["l"], 2)
        self.assertEqual(sorted(set("hello")), ["e", "h", "l", "o"])
        self.assertEqual([c for c in "ab"], ["a", "b"])

    def test_normalization(self):
        import unicodedata

        composed = "\u00e9"  # é одним символом
        decomposed = "e\u0301"  # e + комбинируемый акцент
        self.assertNotEqual(composed, decomposed)
        self.assertEqual(unicodedata.normalize("NFC", decomposed), composed)


if __name__ == "__main__":
    unittest.main()
