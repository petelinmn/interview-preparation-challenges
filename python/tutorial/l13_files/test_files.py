import json
import tempfile
import unittest
from pathlib import Path

from . import count_words, find_files, load_json, parse_env_file, read_csv, read_lines, save_json, write_csv


class FileTestCase(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name)

    def write(self, name, text):
        p = self.root / name
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding="utf-8", newline="")
        return p


class ReadLinesTests(FileTestCase):
    def test_cases(self):
        self.assertEqual(read_lines(self.write("a.txt", "a\nb\n")), ["a", "b"])
        self.assertEqual(read_lines(self.write("b.txt", "a\nb")), ["a", "b"])
        self.assertEqual(read_lines(self.write("c.txt", "")), [])
        self.assertEqual(read_lines(self.write("d.txt", "\n\nx\n")), ["", "", "x"])

    def test_unicode_and_str_path(self):
        p = self.write("u.txt", "привет\nмир\n")
        self.assertEqual(read_lines(str(p)), ["привет", "мир"])

    def test_missing_file(self):
        with self.assertRaises(FileNotFoundError):
            read_lines(self.root / "nope.txt")


class CountWordsTests(FileTestCase):
    def test_cases(self):
        self.assertEqual(count_words(self.write("a.txt", "one two\n three\tfour\n\nfive")), 5)
        self.assertEqual(count_words(self.write("b.txt", "")), 0)
        self.assertEqual(count_words(self.write("c.txt", "  \n \n")), 0)
        self.assertEqual(count_words(self.write("d.txt", "привет мир")), 2)


class CsvTests(FileTestCase):
    def test_round_trip_with_commas_and_quotes(self):
        rows = [{"name": "ann", "note": 'says "hi"'}, {"name": "bob, jr", "note": "x"}]
        path = self.root / "t.csv"
        write_csv(path, rows, ["name", "note"])
        self.assertEqual(read_csv(path), rows)

    def test_header_and_order(self):
        path = self.root / "t.csv"
        write_csv(path, [{"b": "2", "a": "1"}], ["a", "b"])
        self.assertEqual(path.read_text(encoding="utf-8").splitlines(), ["a,b", "1,2"])

    def test_extra_and_missing_keys(self):
        path = self.root / "t.csv"
        write_csv(path, [{"a": "1", "zzz": "ignored"}, {"b": "2"}], ["a", "b"])
        self.assertEqual(read_csv(path), [{"a": "1", "b": ""}, {"a": "", "b": "2"}])

    def test_no_rows(self):
        path = self.root / "t.csv"
        write_csv(path, [], ["a", "b"])
        self.assertEqual(read_csv(path), [])
        self.assertEqual(path.read_text(encoding="utf-8").splitlines(), ["a,b"])

    def test_no_blank_lines_between_rows(self):
        path = self.root / "t.csv"
        write_csv(path, [{"a": "1"}, {"a": "2"}], ["a"])
        raw = path.read_bytes()
        self.assertNotIn(b"\r\r\n", raw)  # признак забытого newline=""
        self.assertEqual(len(raw.splitlines()), 3)

    def test_overwrites(self):
        path = self.root / "t.csv"
        write_csv(path, [{"a": "1"}], ["a"])
        write_csv(path, [{"a": "2"}], ["a"])
        self.assertEqual(read_csv(path), [{"a": "2"}])

    def test_unicode(self):
        path = self.root / "t.csv"
        write_csv(path, [{"имя": "Анна"}], ["имя"])
        self.assertEqual(read_csv(path), [{"имя": "Анна"}])


class JsonTests(FileTestCase):
    def test_save_and_load(self):
        path = self.root / "d.json"
        data = {"b": [1, 2], "a": "Анна", "n": None}
        save_json(path, data)
        self.assertEqual(load_json(path), data)
        text = path.read_text(encoding="utf-8")
        self.assertIn("Анна", text)  # ensure_ascii=False
        self.assertLess(text.index('"a"'), text.index('"b"'))  # sort_keys
        self.assertIn('\n  "a"', text)  # indent=2

    def test_no_temp_file_left_and_replaces(self):
        path = self.root / "d.json"
        save_json(path, {"v": 1})
        save_json(path, {"v": 2})
        self.assertEqual(load_json(path), {"v": 2})
        self.assertEqual(sorted(p.name for p in self.root.iterdir()), ["d.json"])

    def test_failed_serialisation_keeps_old_file(self):
        path = self.root / "d.json"
        save_json(path, {"v": 1})
        with self.assertRaises(TypeError):
            save_json(path, {"v": {1, 2}})
        self.assertEqual(load_json(path), {"v": 1})
        self.assertEqual(sorted(p.name for p in self.root.iterdir()), ["d.json"])

    def test_load_missing_gives_default(self):
        self.assertIsNone(load_json(self.root / "nope.json"))
        self.assertEqual(load_json(self.root / "nope.json", {"x": 1}), {"x": 1})

    def test_load_invalid_raises_value_error(self):
        p = self.write("bad.json", "{oops")
        with self.assertRaises(ValueError):
            load_json(p)

    def test_stored_falsy_values_are_not_default(self):
        save_json(self.root / "z.json", 0)
        self.assertEqual(load_json(self.root / "z.json", "dflt"), 0)

    def test_accepts_str_paths(self):
        path = str(self.root / "s.json")
        save_json(path, [1])
        self.assertEqual(load_json(path), [1])


class FindFilesTests(FileTestCase):
    def test_recursive_sorted_relative(self):
        for name in ("b.py", "a.py", "sub/c.py", "sub/deep/d.py", "x.txt", "sub/y.txt"):
            self.write(name, "")
        self.assertEqual(find_files(self.root, ".py"), ["a.py", "b.py", "sub/c.py", "sub/deep/d.py"])
        self.assertEqual(find_files(str(self.root), ".txt"), ["sub/y.txt", "x.txt"])

    def test_directories_and_nothing_found(self):
        (self.root / "dir.py").mkdir()  # папка с «подходящим» именем
        self.assertEqual(find_files(self.root, ".py"), [])
        self.assertEqual(find_files(self.root, ".zzz"), [])


class ParseEnvFileTests(FileTestCase):
    def test_basic(self):
        p = self.write(".env", "# comment\nHOST=localhost\n\n  PORT = 8080 \nEMPTY=\nURL=http://x?a=1\n")
        self.assertEqual(parse_env_file(p), {"HOST": "localhost", "PORT": "8080", "EMPTY": "", "URL": "http://x?a=1"})

    def test_quotes(self):
        p = self.write(".env", "A=\"hello world\"\nB='single'\nC=\"unbalanced\nD=\"\"\n")
        self.assertEqual(parse_env_file(p), {"A": "hello world", "B": "single", "C": '"unbalanced', "D": ""})

    def test_invalid_line_reports_number(self):
        p = self.write(".env", "A=1\n\nbroken line\n")
        with self.assertRaisesRegex(ValueError, "3"):
            parse_env_file(p)

    def test_empty_file(self):
        self.assertEqual(parse_env_file(self.write(".env", "")), {})
        self.assertEqual(parse_env_file(self.write("c.env", "# only comments\n")), {})

    def test_later_value_wins(self):
        self.assertEqual(parse_env_file(self.write(".env", "A=1\nA=2\n")), {"A": "2"})


if __name__ == "__main__":
    unittest.main()
