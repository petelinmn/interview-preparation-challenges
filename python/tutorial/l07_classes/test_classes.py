import unittest

from . import Account, InsufficientFunds, Rect, Temperature, Ticker, Vec2


class RectTests(unittest.TestCase):
    def test_basics(self):
        r = Rect(3, 4)
        self.assertEqual((r.area(), r.perimeter()), (12, 14))
        self.assertFalse(r.is_square())
        self.assertTrue(Rect.square(2).is_square())
        self.assertEqual(Rect.square(2), Rect(2, 2))

    def test_scale_mutates_in_place(self):
        r = Rect(1, 2)
        self.assertIsNone(r.scale(3))
        self.assertEqual(r, Rect(3, 6))

    def test_fits_into(self):
        small, big = Rect(1, 2), Rect(2, 2)
        self.assertTrue(small.fits_into(big))
        self.assertTrue(small.fits_into(small))
        self.assertFalse(big.fits_into(small))
        self.assertFalse(Rect(3, 1).fits_into(big))

    def test_repr_and_eq(self):
        self.assertEqual(repr(Rect(3, 4)), "Rect(3, 4)")
        self.assertEqual(repr(Rect(1.5, 2)), "Rect(1.5, 2)")
        self.assertNotEqual(Rect(1, 2), Rect(2, 1))
        self.assertNotEqual(Rect(1, 2), (1, 2))
        self.assertFalse(Rect(1, 2) == "x")

    def test_classmethod_works_with_subclass(self):
        class Tile(Rect):
            pass

        self.assertIsInstance(Tile.square(1), Tile)


class TickerTests(unittest.TestCase):
    def test_flow(self):
        t = Ticker()
        self.assertEqual(t.value, 0)
        self.assertEqual(t.incr(), 1)
        self.assertEqual(t.incr(), 2)
        self.assertEqual(t.value, 2)
        t.reset()
        self.assertEqual(t.value, 0)

    def test_value_is_read_only(self):
        with self.assertRaises(AttributeError):
            Ticker().value = 5

    def test_instances_independent(self):
        a, b = Ticker(), Ticker()
        a.incr()
        self.assertEqual(b.value, 0)


class AccountTests(unittest.TestCase):
    def test_deposit_withdraw(self):
        a = Account("ann", 100)
        a.deposit(50)
        a.withdraw(30)
        self.assertEqual((a.owner, a.balance), ("ann", 120))
        self.assertEqual(Account("x").balance, 0)

    def test_validation(self):
        a = Account("x", 10)
        for bad in (0, -5):
            with self.subTest(amount=bad):
                with self.assertRaises(ValueError):
                    a.deposit(bad)
                with self.assertRaises(ValueError):
                    a.withdraw(bad)
        with self.assertRaises(ValueError):
            Account("x", -1)
        self.assertEqual(a.balance, 10)

    def test_insufficient_funds_keeps_balance(self):
        a = Account("x", 10)
        with self.assertRaises(InsufficientFunds) as ctx:
            a.withdraw(11)
        self.assertEqual((ctx.exception.needed, ctx.exception.available), (11, 10))
        self.assertEqual(a.balance, 10)
        a.withdraw(10)
        self.assertEqual(a.balance, 0)

    def test_balance_is_read_only(self):
        with self.assertRaises(AttributeError):
            Account("x").balance = 1000


class Vec2Tests(unittest.TestCase):
    def test_repr_eq_hash(self):
        self.assertEqual(repr(Vec2(1, 2)), "Vec2(1, 2)")
        self.assertEqual(Vec2(1, 2), Vec2(1, 2))
        self.assertNotEqual(Vec2(1, 2), Vec2(2, 1))
        self.assertEqual(len({Vec2(1, 2), Vec2(1, 2), Vec2(0, 0)}), 2)
        self.assertEqual({Vec2(1, 2): "a"}[Vec2(1, 2)], "a")

    def test_arithmetic(self):
        a, b = Vec2(1, 2), Vec2(3, -4)
        self.assertEqual(a + b, Vec2(4, -2))
        self.assertEqual(a - b, Vec2(-2, 6))
        self.assertEqual(a * 3, Vec2(3, 6))
        self.assertEqual(3 * a, Vec2(3, 6))
        self.assertEqual(a * 0.5, Vec2(0.5, 1.0))
        self.assertEqual(-a, Vec2(-1, -2))

    def test_unsupported_operands(self):
        v = Vec2(1, 1)
        with self.assertRaises(TypeError):
            v + 1
        with self.assertRaises(TypeError):
            v * "a"
        with self.assertRaises(TypeError):
            v * v
        self.assertIs(v.__add__(5), NotImplemented)
        self.assertIs(v.__mul__("a"), NotImplemented)

    def test_abs_bool_iter(self):
        self.assertEqual(abs(Vec2(3, 4)), 5.0)
        self.assertTrue(Vec2(0, 1))
        self.assertTrue(Vec2(-1, 0))
        self.assertFalse(Vec2(0, 0))
        x, y = Vec2(7, 8)
        self.assertEqual((x, y), (7, 8))
        self.assertEqual(list(Vec2(1, 2)), [1, 2])

    def test_operands_are_not_mutated(self):
        a = Vec2(1, 2)
        _ = a + Vec2(1, 1)
        _ = a * 5
        self.assertEqual(a, Vec2(1, 2))


class TemperatureTests(unittest.TestCase):
    def test_conversions(self):
        t = Temperature(100)
        self.assertAlmostEqual(t.fahrenheit, 212)
        self.assertAlmostEqual(t.kelvin, 373.15)
        self.assertAlmostEqual(Temperature(0).fahrenheit, 32)
        self.assertAlmostEqual(Temperature(-40).fahrenheit, -40)

    def test_setters(self):
        t = Temperature(0)
        t.celsius = 25
        self.assertEqual(t.celsius, 25)
        t.fahrenheit = 212
        self.assertAlmostEqual(t.celsius, 100)

    def test_from_fahrenheit(self):
        self.assertAlmostEqual(Temperature.from_fahrenheit(32).celsius, 0)
        self.assertAlmostEqual(Temperature.from_fahrenheit(212).celsius, 100)
        self.assertIsInstance(Temperature.from_fahrenheit(50), Temperature)

    def test_validation(self):
        with self.assertRaises(ValueError):
            Temperature(-300)
        t = Temperature(10)
        with self.assertRaises(ValueError):
            t.celsius = -273.16
        with self.assertRaises(ValueError):
            t.fahrenheit = -1000
        self.assertEqual(t.celsius, 10)  # не изменилась
        Temperature(-273.15)  # граница допустима

    def test_kelvin_read_only(self):
        with self.assertRaises(AttributeError):
            Temperature(0).kelvin = 1


if __name__ == "__main__":
    unittest.main()
