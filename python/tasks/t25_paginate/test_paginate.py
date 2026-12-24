import unittest

from . import cursor_page, decode_cursor, encode_cursor, iter_pages, paginate

DATA = [{"id": i} for i in range(1, 8)]


class OffsetTests(unittest.TestCase):
    def test_pages(self):
        result = paginate(list(range(10)), 2, 3)
        self.assertEqual(result["items"], [3, 4, 5])
        self.assertEqual((result["total"], result["pages"]), (10, 4))
        self.assertTrue(result["has_next"])
        self.assertTrue(result["has_prev"])

    def test_last_and_out_of_range(self):
        last = paginate(list(range(10)), 4, 3)
        self.assertEqual((last["items"], last["has_next"]), ([9], False))
        beyond = paginate(list(range(10)), 9, 3)
        self.assertEqual((beyond["items"], beyond["has_next"]), ([], False))

    def test_exact_multiple_and_empty(self):
        self.assertEqual(paginate(list(range(6)), 2, 3)["has_next"], False)
        empty = paginate([], 1, 5)
        self.assertEqual((empty["items"], empty["pages"], empty["has_prev"]), ([], 0, False))

    def test_validation(self):
        for page, per in [(0, 5), (1, 0), (-1, 5)]:
            with self.assertRaises(ValueError):
                paginate([], page, per)


class CursorTests(unittest.TestCase):
    def test_walk(self):
        first = cursor_page(DATA, 3)
        self.assertEqual([i["id"] for i in first["items"]], [1, 2, 3])
        self.assertEqual(first["next_cursor"], 3)
        second = cursor_page(DATA, 3, after=first["next_cursor"])
        self.assertEqual([i["id"] for i in second["items"]], [4, 5, 6])
        last = cursor_page(DATA, 3, after=second["next_cursor"])
        self.assertEqual(([i["id"] for i in last["items"]], last["next_cursor"]), ([7], None))

    def test_exact_end_has_no_cursor(self):
        self.assertIsNone(cursor_page(DATA[:3], 3)["next_cursor"])

    def test_stable_when_new_items_appear_at_the_end(self):
        page = cursor_page(DATA, 3)
        grown = DATA + [{"id": 100}]
        nxt = cursor_page(grown, 3, after=page["next_cursor"])
        self.assertEqual([i["id"] for i in nxt["items"]], [4, 5, 6])

    def test_limit_validation(self):
        with self.assertRaises(ValueError):
            cursor_page(DATA, 0)

    def test_iter_pages_streams_everything(self):
        fetched = []

        def fetch(after, limit):
            fetched.append(after)
            return cursor_page(DATA, limit, after)

        self.assertEqual([i["id"] for i in iter_pages(fetch, 3)], [1, 2, 3, 4, 5, 6, 7])
        self.assertEqual(fetched, [None, 3, 6])

    def test_iter_pages_is_lazy(self):
        calls = []

        def fetch(after, limit):
            calls.append(after)
            return cursor_page(DATA, limit, after)

        it = iter_pages(fetch, 2)
        self.assertEqual(calls, [])
        next(it)
        self.assertEqual(len(calls), 1)


class CursorEncodingTests(unittest.TestCase):
    def test_round_trip(self):
        for value in [42, "abc", {"id": 5, "t": [1, 2]}, None]:
            self.assertEqual(decode_cursor(encode_cursor(value)), value)

    def test_url_safe_and_unpadded(self):
        text = encode_cursor({"k": "???>>>"})
        self.assertNotIn("=", text)
        self.assertRegex(text, r"^[A-Za-z0-9_-]+$")

    def test_garbage(self):
        for bad in ["", "!!!", "abc$", "bm90IGpzb24"]:
            with self.assertRaises(ValueError):
                decode_cursor(bad)
