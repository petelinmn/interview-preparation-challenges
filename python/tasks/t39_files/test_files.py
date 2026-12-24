import hashlib
import tempfile
import unittest
from pathlib import Path

from . import dir_size, file_hash, find_duplicates, human_size, safe_join, tree


class TempDirCase(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self._tmp.cleanup)
        self.root = Path(self._tmp.name)

    def write(self, rel, content=b""):
        path = self.root / rel
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content if isinstance(content, bytes) else content.encode())
        return path


class HashTests(TempDirCase):
    def test_matches_hashlib_and_works_with_small_chunks(self):
        path = self.write("a.bin", b"hello world" * 1000)
        expected = hashlib.sha256(b"hello world" * 1000).hexdigest()
        self.assertEqual(file_hash(path), expected)
        self.assertEqual(file_hash(str(path), chunk_size=7), expected)
        self.assertEqual(file_hash(path, algo="md5"), hashlib.md5(b"hello world" * 1000).hexdigest())

    def test_empty_file(self):
        self.assertEqual(file_hash(self.write("e"), "sha1"), hashlib.sha1(b"").hexdigest())


class DuplicatesTests(TempDirCase):
    def test_groups_are_sorted_and_recursive(self):
        a = self.write("b/one.txt", "same")
        b = self.write("a/two.txt", "same")
        c = self.write("c/deep/three.txt", "same")
        self.write("x.txt", "different")
        d1 = self.write("p.txt", "other")
        d2 = self.write("q/p2.txt", "other")
        result = find_duplicates(self.root)
        self.assertEqual(result, [sorted([a, b, c]), [d1, d2]])

    def test_same_size_different_content_is_not_a_duplicate(self):
        self.write("a", "abc")
        self.write("b", "abd")
        self.assertEqual(find_duplicates(self.root), [])

    def test_unique_sizes_are_never_read(self):
        self.write("a", "1")
        self.write("b", "22")
        import sys

        module = sys.modules[find_duplicates.__module__]
        original = module.file_hash
        calls = []
        module.file_hash = lambda *a, **k: calls.append(a) or original(*a, **k)
        try:
            find_duplicates(self.root)
        finally:
            module.file_hash = original
        self.assertEqual(calls, [])

    def test_empty_files_are_duplicates_of_each_other(self):
        a, b = self.write("e1"), self.write("e2")
        self.assertEqual(find_duplicates(self.root), [[a, b]])

    def test_empty_directory(self):
        self.assertEqual(find_duplicates(self.root), [])


class SizeTests(TempDirCase):
    def test_dir_size(self):
        self.write("a", b"12345")
        self.write("d/b", b"123")
        self.assertEqual(dir_size(self.root), 8)
        self.assertEqual(dir_size(self.root / "d"), 3)

    def test_human_size(self):
        cases = {0: "0 B", 1: "1 B", 1023: "1023 B", 1024: "1.0 KB", 1536: "1.5 KB",
                 1048576: "1.0 MB", 5 * 1024**3: "5.0 GB", 1024**4: "1.0 TB", 1024**5: "1024.0 TB"}
        for n, text in cases.items():
            with self.subTest(n=n):
                self.assertEqual(human_size(n), text)
        with self.assertRaises(ValueError):
            human_size(-1)


class SafeJoinTests(TempDirCase):
    def test_inside(self):
        self.assertEqual(safe_join(self.root, "a", "b.txt"), (self.root / "a" / "b.txt").resolve())
        self.assertEqual(safe_join(self.root, "a/../b"), (self.root / "b").resolve())
        self.assertEqual(safe_join(self.root), self.root.resolve())

    def test_traversal_is_rejected(self):
        for parts in [("..",), ("a", "..", "..", "etc"), ("../x",)]:
            with self.subTest(parts=parts):
                with self.assertRaises(ValueError):
                    safe_join(self.root, *parts)

    def test_absolute_part_is_rejected(self):
        outside = Path(tempfile.gettempdir()).parent.resolve() / "elsewhere"
        with self.assertRaises(ValueError):
            safe_join(self.root, str(outside))

    def test_sibling_with_common_prefix_is_not_inside(self):
        sibling = Path(str(self.root) + "_evil")
        with self.assertRaises(ValueError):
            safe_join(self.root, "..", sibling.name)


class TreeTests(TempDirCase):
    def test_tree_layout(self):
        self.write("b.txt")
        self.write("A.txt")
        self.write("src/main.py")
        self.write("src/util/helpers.py")
        self.write("docs/readme.md")
        self.assertEqual(
            tree(self.root),
            ["docs/", "  readme.md", "src/", "  util/", "    helpers.py", "  main.py", "A.txt", "b.txt"],
        )

    def test_max_depth(self):
        self.write("a/b/c.txt")
        self.write("top.txt")
        self.assertEqual(tree(self.root, max_depth=1), ["a/", "top.txt"])
        self.assertEqual(tree(self.root, max_depth=2), ["a/", "  b/", "top.txt"])

    def test_empty(self):
        self.assertEqual(tree(self.root), [])
