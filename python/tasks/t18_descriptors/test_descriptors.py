import unittest

from . import Account, Temperature, Typed


class TypedTests(unittest.TestCase):
    def test_values_are_per_instance(self):
        a, b = Account("ann", 10), Account("bob", 20)
        self.assertEqual((a.balance, b.balance), (10, 20))
        a.balance = 99
        self.assertEqual(b.balance, 20)

    def test_type_check_names_the_field(self):
        a = Account("ann")
        with self.assertRaisesRegex(TypeError, "balance"):
            a.balance = "10"
        with self.assertRaisesRegex(TypeError, "owner"):
            a.owner = 5

    def test_bool_is_not_int(self):
        self.assertEqual(Account("ann", 5).balance, 5)
        with self.assertRaises(TypeError):
            Account("ann", True)

    def test_bounds(self):
        with self.assertRaises(ValueError):
            Account("ann", -1)

    def test_none_handling(self):
        a = Account("ann")
        self.assertIsNone(a.nickname)
        a.nickname = "an"
        a.nickname = None
        with self.assertRaises(TypeError):
            a.owner = None

    def test_validation_applies_on_every_assignment(self):
        a = Account("ann", 5)
        with self.assertRaises(ValueError):
            a.balance = -5
        self.assertEqual(a.balance, 5)

    def test_class_access_returns_descriptor(self):
        self.assertIsInstance(Account.balance, Typed)

    def test_missing_value_and_delete(self):
        class M:
            x = Typed(int)

        m = M()
        with self.assertRaises(AttributeError):
            m.x
        m.x = 1
        del m.x
        with self.assertRaises(AttributeError):
            m.x
        with self.assertRaises(AttributeError):
            del m.x

    def test_stored_in_instance_dict_under_private_name(self):
        a = Account("ann", 5)
        self.assertEqual(a.__dict__["_balance"], 5)

    def test_balance_formatted(self):
        self.assertEqual(Account("a", 1234567).balance_formatted, "1,234,567 USD")
        self.assertEqual(Account("a").balance_formatted, "0 USD")


class TemperatureTests(unittest.TestCase):
    def test_conversions(self):
        t = Temperature(100)
        self.assertAlmostEqual(t.fahrenheit, 212.0)
        self.assertAlmostEqual(t.kelvin, 373.15)

    def test_fahrenheit_setter(self):
        t = Temperature()
        t.fahrenheit = 32
        self.assertAlmostEqual(t.celsius, 0.0)
        t.fahrenheit = 212
        self.assertAlmostEqual(t.celsius, 100.0)

    def test_kelvin_is_read_only(self):
        with self.assertRaises(AttributeError):
            Temperature().kelvin = 5

    def test_absolute_zero(self):
        with self.assertRaises(ValueError):
            Temperature(-300)
        t = Temperature(-273.15)
        with self.assertRaises(ValueError):
            t.fahrenheit = -500
        self.assertAlmostEqual(t.celsius, -273.15)
