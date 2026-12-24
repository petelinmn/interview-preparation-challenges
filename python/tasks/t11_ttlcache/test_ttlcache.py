import unittest

from . import TTLCache


class Clock:
    def __init__(self):
        self.now = 100.0

    def __call__(self):
        return self.now

    def advance(self, seconds):
        self.now += seconds


class TTLCacheTests(unittest.TestCase):
    def setUp(self):
        self.clock = Clock()

    def make(self, ttl=10, **kw):
        return TTLCache(ttl, clock=self.clock, **kw)

    def test_get_before_and_after_expiry(self):
        cache = self.make()
        cache.set("a", 1)
        self.clock.advance(9.9)
        self.assertEqual(cache.get("a"), 1)
        self.clock.advance(0.1)
        self.assertIsNone(cache.get("a"))
        self.assertEqual(cache.get("a", "dflt"), "dflt")

    def test_per_entry_ttl(self):
        cache = self.make()
        cache.set("short", 1, ttl=1)
        cache.set("long", 2)
        self.clock.advance(5)
        self.assertNotIn("short", cache)
        self.assertIn("long", cache)

    def test_overwrite_resets_lifetime(self):
        cache = self.make()
        cache.set("a", 1)
        self.clock.advance(8)
        cache.set("a", 2)
        self.clock.advance(8)
        self.assertEqual(cache.get("a"), 2)

    def test_len_counts_only_live(self):
        cache = self.make()
        cache.set("a", 1, ttl=1)
        cache.set("b", 2)
        self.assertEqual(len(cache), 2)
        self.clock.advance(2)
        self.assertEqual(len(cache), 1)

    def test_cleanup_returns_count(self):
        cache = self.make()
        for i in range(3):
            cache.set(i, i, ttl=1)
        cache.set("keep", 1)
        self.clock.advance(1)
        self.assertEqual(cache.cleanup(), 3)
        self.assertEqual(cache.cleanup(), 0)
        self.assertEqual(len(cache), 1)

    def test_max_size_evicts_soonest_expiring(self):
        cache = self.make(max_size=2)
        cache.set("a", 1, ttl=5)
        cache.set("b", 2, ttl=50)
        cache.set("c", 3, ttl=20)
        self.assertNotIn("a", cache)
        self.assertEqual((cache.get("b"), cache.get("c")), (2, 3))

    def test_max_size_prefers_dropping_expired(self):
        cache = self.make(max_size=2)
        cache.set("a", 1, ttl=1)
        cache.set("b", 2, ttl=100)
        self.clock.advance(2)
        cache.set("c", 3)
        self.assertIn("b", cache)
        self.assertIn("c", cache)

    def test_overwrite_at_capacity_does_not_evict(self):
        cache = self.make(max_size=2)
        cache.set("a", 1)
        cache.set("b", 2)
        cache.set("a", 3)
        self.assertEqual((cache.get("a"), cache.get("b")), (3, 2))

    def test_get_or_set(self):
        cache = self.make()
        calls = []
        self.assertEqual(cache.get_or_set("k", lambda: calls.append(1) or "v"), "v")
        self.assertEqual(cache.get_or_set("k", lambda: calls.append(1) or "other"), "v")
        self.assertEqual(len(calls), 1)

    def test_get_or_set_caches_falsy_values(self):
        cache = self.make()
        calls = []
        for _ in range(2):
            cache.get_or_set("k", lambda: calls.append(1) or 0)
        self.assertEqual(len(calls), 1)

    def test_get_or_set_does_not_cache_errors(self):
        cache = self.make()

        def boom():
            raise RuntimeError

        with self.assertRaises(RuntimeError):
            cache.get_or_set("k", boom)
        self.assertNotIn("k", cache)

    def test_validation(self):
        for kwargs in [dict(ttl=0), dict(ttl=-1), dict(ttl=1, max_size=0)]:
            with self.assertRaises(ValueError):
                TTLCache(**kwargs)
