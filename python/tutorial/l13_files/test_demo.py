"""Примеры к уроку 13. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l13_files.test_demo -v
"""
import csv
import io
import json
import os
import tempfile
import unittest
from pathlib import Path


class Demo(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self._tmp.cleanup)
        self.root = Path(self._tmp.name)

    def test_read_write_text(self):
        p = self.root / "a.txt"
        p.write_text("привет\nмир\n", encoding="utf-8", newline="\n")
        self.assertEqual(p.read_text(encoding="utf-8"), "привет\nмир\n")
        self.assertEqual(p.read_text(encoding="utf-8").splitlines(), ["привет", "мир"])
        self.assertEqual(p.stat().st_size, 20)  # байты, а не символы

    def test_open_modes_and_lazy_lines(self):
        p = self.root / "log.txt"
        with open(p, "w", encoding="utf-8") as f:
            f.write("a\n")
        with open(p, "a", encoding="utf-8") as f:  # дописывание
            f.write("b\n")
        with open(p, encoding="utf-8") as f:
            self.assertEqual([line.rstrip("\n") for line in f], ["a", "b"])
        with open(p, "w", encoding="utf-8"):
            pass  # режим "w" обнулил файл
        self.assertEqual(p.read_text(), "")
        with self.assertRaises(FileExistsError):
            open(p, "x")  # "x": только создание

    def test_bytes(self):
        p = self.root / "b.bin"
        p.write_bytes(b"\x00\x01")
        with open(p, "rb") as f:
            self.assertEqual(f.read(), b"\x00\x01")

    def test_pathlib_basics(self):
        p = self.root / "dir" / "report.final.txt"
        self.assertEqual((p.name, p.suffix, p.stem), ("report.final.txt", ".txt", "report.final"))
        self.assertEqual(p.parent.name, "dir")
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text("x")
        self.assertTrue(p.exists() and p.is_file() and p.parent.is_dir())
        self.assertEqual([c.name for c in p.parent.iterdir()], ["report.final.txt"])
        self.assertEqual(p.with_suffix(".md").name, "report.final.md")
        p.unlink()
        self.assertFalse(p.exists())

    def test_glob(self):
        (self.root / "sub").mkdir()
        for name in ("a.py", "b.txt", "sub/c.py"):
            (self.root / name).write_text("")
        self.assertEqual(sorted(p.name for p in self.root.glob("*.py")), ["a.py"])
        self.assertEqual(sorted(p.name for p in self.root.rglob("*.py")), ["a.py", "c.py"])
        rel = sorted(p.relative_to(self.root).as_posix() for p in self.root.rglob("*") if p.is_file())
        self.assertEqual(rel, ["a.py", "b.txt", "sub/c.py"])

    def test_missing_file(self):
        with self.assertRaises(FileNotFoundError):
            (self.root / "nope.txt").read_text()
        self.assertTrue(issubclass(FileNotFoundError, OSError))

    def test_json_round_trip_and_gotchas(self):
        data = {"name": "Анна", "tags": ["a", "b"], "score": 1.5, "ok": True, "none": None}
        text = json.dumps(data, ensure_ascii=False, sort_keys=True)
        self.assertEqual(text, '{"name": "Анна", "none": null, "ok": true, "score": 1.5, "tags": ["a", "b"]}')
        self.assertEqual(json.loads(text), data)
        self.assertEqual(json.loads(json.dumps({1: "a"})), {"1": "a"})  # ключи становятся строками
        self.assertEqual(json.loads(json.dumps((1, 2))), [1, 2])  # кортеж -> список
        self.assertEqual(json.dumps("Анна"), '"\\u0410\\u043d\\u043d\\u0430"')  # без ensure_ascii=False
        with self.assertRaises(json.JSONDecodeError):
            json.loads("{bad json}")
        with self.assertRaises(TypeError):
            json.dumps({"s": {1, 2}})  # множества не сериализуются
        self.assertEqual(json.dumps({"s": {1}}, default=list), '{"s": [1]}')

    def test_json_files(self):
        p = self.root / "data.json"
        with open(p, "w", encoding="utf-8") as f:
            json.dump({"a": [1, 2]}, f, indent=2)
        with open(p, encoding="utf-8") as f:
            self.assertEqual(json.load(f), {"a": [1, 2]})
        self.assertIn('\n  "a"', p.read_text())  # indent=2

    def test_csv(self):
        p = self.root / "t.csv"
        rows = [{"name": "ann", "age": "30"}, {"name": "bob, jr", "age": "25"}]
        with open(p, "w", encoding="utf-8", newline="") as f:  # newline="" обязательно
            w = csv.DictWriter(f, fieldnames=["name", "age"])
            w.writeheader()
            w.writerows(rows)
        with open(p, encoding="utf-8", newline="") as f:
            self.assertEqual(list(csv.DictReader(f)), rows)  # значения — строки
        self.assertIn('"bob, jr"', p.read_text())  # запятая внутри поля экранируется кавычками
        reader = csv.reader(io.StringIO("a;b\n1;2\n"), delimiter=";")
        self.assertEqual(list(reader), [["a", "b"], ["1", "2"]])

    def test_atomic_replace(self):
        target = self.root / "state.json"
        target.write_text('{"v": 1}')
        tmp = target.with_name(target.name + ".tmp")
        tmp.write_text('{"v": 2}')
        os.replace(tmp, target)  # атомарно подменяет файл
        self.assertEqual(json.loads(target.read_text()), {"v": 2})
        self.assertFalse(tmp.exists())

    def test_environment(self):
        os.environ["TUTORIAL_DEMO_VAR"] = "42"
        self.addCleanup(os.environ.pop, "TUTORIAL_DEMO_VAR", None)
        self.assertEqual(os.environ.get("TUTORIAL_DEMO_VAR"), "42")
        self.assertEqual(os.environ.get("TUTORIAL_DEFINITELY_MISSING", "dflt"), "dflt")


if __name__ == "__main__":
    unittest.main()
