import unittest

from . import Playlist


class PlaylistTests(unittest.TestCase):
    def test_basics(self):
        p = Playlist(["a", "b", "c"])
        self.assertEqual(len(p), 3)
        self.assertTrue(p)
        self.assertFalse(Playlist())
        self.assertIn("b", p)
        self.assertNotIn("z", p)

    def test_copies_input(self):
        source = ["a"]
        p = Playlist(source)
        source.append("b")
        self.assertEqual(len(p), 1)

    def test_indexing_and_slicing(self):
        p = Playlist(["a", "b", "c", "d"])
        self.assertEqual((p[0], p[-1]), ("a", "d"))
        with self.assertRaises(IndexError):
            p[4]
        sliced = p[1:3]
        self.assertIsInstance(sliced, Playlist)
        self.assertEqual(sliced, Playlist(["b", "c"]))
        self.assertEqual(p[::-1], Playlist(["d", "c", "b", "a"]))

    def test_iteration_is_independent(self):
        p = Playlist(["a", "b"])
        pairs = [(x, y) for x in p for y in p]
        self.assertEqual(len(pairs), 4)
        self.assertEqual(list(p), ["a", "b"])
        self.assertEqual(list(p), ["a", "b"])
        self.assertEqual(list(reversed(p)), ["b", "a"])

    def test_add_and_mul(self):
        p, q = Playlist(["a"]), Playlist(["b"])
        self.assertEqual(p + q, Playlist(["a", "b"]))
        self.assertEqual(p, Playlist(["a"]))
        self.assertEqual(p * 3, Playlist(["a", "a", "a"]))
        self.assertEqual(p * 0, Playlist())
        with self.assertRaises(TypeError):
            p + ["x"]
        with self.assertRaises(ValueError):
            p * -1

    def test_equality_and_hash(self):
        self.assertEqual(Playlist(["a"]), Playlist(["a"]))
        self.assertNotEqual(Playlist(["a"]), Playlist(["b"]))
        self.assertNotEqual(Playlist(["a"]), ["a"])
        with self.assertRaises(TypeError):
            hash(Playlist())
        with self.assertRaises(TypeError):
            {Playlist(): 1}

    def test_mutation(self):
        p = Playlist(["a", "b", "a"])
        p.add("c")
        p.remove("a")
        self.assertEqual(list(p), ["b", "a", "c"])
        with self.assertRaises(ValueError):
            p.remove("zzz")

    def test_move(self):
        p = Playlist(["a", "b", "c", "d"])
        p.move(0, 2)
        self.assertEqual(list(p), ["b", "c", "a", "d"])
        p.move(3, 0)
        self.assertEqual(list(p), ["d", "b", "c", "a"])

    def test_repr_and_str(self):
        p = Playlist(["a", "b"])
        self.assertEqual(repr(p), "Playlist(['a', 'b'])")
        self.assertEqual(str(p), "a, b")
        self.assertEqual(str(Playlist()), "")
