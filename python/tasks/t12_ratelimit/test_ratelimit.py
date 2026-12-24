import unittest

from . import RateLimiter


class Clock:
    def __init__(self):
        self.now = 0.0

    def __call__(self):
        return self.now


class RateLimiterTests(unittest.TestCase):
    def setUp(self):
        self.clock = Clock()

    def make(self, rate=1, capacity=3):
        return RateLimiter(rate, capacity, clock=self.clock)

    def test_burst_up_to_capacity_then_denied(self):
        limiter = self.make()
        self.assertEqual([limiter.allow("a") for _ in range(4)], [True, True, True, False])

    def test_refills_over_time(self):
        limiter = self.make(rate=2)
        for _ in range(3):
            limiter.allow("a")
        self.clock.now += 0.5
        self.assertTrue(limiter.allow("a"))
        self.assertFalse(limiter.allow("a"))

    def test_never_exceeds_capacity(self):
        limiter = self.make()
        self.clock.now += 1000
        self.assertEqual([limiter.allow("a") for _ in range(4)], [True, True, True, False])

    def test_fractional_tokens_accumulate(self):
        limiter = self.make(rate=1, capacity=1)
        self.assertTrue(limiter.allow("a"))
        for _ in range(3):
            self.clock.now += 0.25
            self.assertFalse(limiter.allow("a"))
        self.clock.now += 0.25
        self.assertTrue(limiter.allow("a"))

    def test_keys_are_independent(self):
        limiter = self.make(capacity=1)
        self.assertTrue(limiter.allow("a"))
        self.assertFalse(limiter.allow("a"))
        self.assertTrue(limiter.allow("b"))
        self.assertEqual(len(limiter), 2)

    def test_cost(self):
        limiter = self.make(capacity=5)
        self.assertTrue(limiter.allow("a", cost=4))
        self.assertFalse(limiter.allow("a", cost=2))
        self.assertTrue(limiter.allow("a", cost=1))

    def test_denied_request_does_not_consume(self):
        limiter = self.make(capacity=2)
        self.assertFalse(limiter.allow("a", cost=3))
        self.assertTrue(limiter.allow("a", cost=2))

    def test_retry_after(self):
        limiter = self.make(rate=2, capacity=2)
        self.assertEqual(limiter.retry_after("a"), 0.0)
        limiter.allow("a")
        limiter.allow("a")
        self.assertAlmostEqual(limiter.retry_after("a"), 0.5)
        self.assertAlmostEqual(limiter.retry_after("a", cost=2), 1.0)
        self.clock.now += 0.5
        self.assertAlmostEqual(limiter.retry_after("a"), 0.0)

    def test_retry_after_rejects_oversized_cost(self):
        with self.assertRaises(ValueError):
            self.make(capacity=2).retry_after("a", cost=3)

    def test_validation(self):
        for rate, cap in [(0, 1), (-1, 1), (1, 0), (1, 1.5)]:
            with self.assertRaises(ValueError):
                RateLimiter(rate, cap)
