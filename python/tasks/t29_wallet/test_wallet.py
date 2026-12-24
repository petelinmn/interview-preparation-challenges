import unittest
from decimal import Decimal

from . import Wallet, WalletError

try:
    from . import InsufficientFunds, InvalidAmount, UnknownCurrency
except ImportError:  # заготовка: имена появятся после решения
    InsufficientFunds = InvalidAmount = UnknownCurrency = WalletError


class WalletTests(unittest.TestCase):
    def test_hierarchy(self):
        self.assertTrue(issubclass(InsufficientFunds, WalletError))
        self.assertTrue(issubclass(UnknownCurrency, ValueError))
        self.assertTrue(issubclass(InvalidAmount, ValueError))
        self.assertTrue(issubclass(InvalidAmount, WalletError))

    def test_deposit_withdraw_and_balance_format(self):
        w = Wallet()
        w.deposit("USD", "10.5")
        w.deposit("usd", 5)
        w.withdraw("USD", Decimal("0.25"))
        self.assertEqual(w.balance("USD"), Decimal("15.25"))
        self.assertEqual(str(w.balance("EUR")), "0.00")

    def test_float_is_rejected(self):
        with self.assertRaises(TypeError):
            Wallet().deposit("USD", 0.1)

    def test_invalid_amounts(self):
        w = Wallet()
        for bad in [0, -1, "0", "1.234", "abc", Decimal("NaN"), Decimal("Infinity")]:
            with self.subTest(amount=bad):
                with self.assertRaises(InvalidAmount):
                    w.deposit("USD", bad)

    def test_unknown_currency(self):
        with self.assertRaises(UnknownCurrency):
            Wallet().deposit("GBP", 1)
        with self.assertRaises(UnknownCurrency):
            Wallet().balance("XXX")

    def test_insufficient_funds_has_details_and_keeps_balance(self):
        w = Wallet()
        w.deposit("USD", 10)
        with self.assertRaises(InsufficientFunds) as ctx:
            w.withdraw("USD", 11)
        self.assertEqual((ctx.exception.currency, ctx.exception.balance, ctx.exception.requested),
                         ("USD", Decimal("10"), Decimal("11")))
        self.assertEqual(w.balance("USD"), Decimal("10.00"))

    def test_transfer_is_atomic(self):
        a, b = Wallet(), Wallet(("USD",))
        a.deposit("EUR", 10)
        with self.assertRaises(UnknownCurrency):
            a.transfer(b, "EUR", 5)
        self.assertEqual(a.balance("EUR"), Decimal("10.00"))
        a.deposit("USD", 10)
        with self.assertRaises(InsufficientFunds):
            a.transfer(b, "USD", 50)
        self.assertEqual((a.balance("USD"), b.balance("USD")), (Decimal("10.00"), Decimal("0.00")))
        a.transfer(b, "USD", "4.5")
        self.assertEqual((a.balance("USD"), b.balance("USD")), (Decimal("5.50"), Decimal("4.50")))
        self.assertEqual(a.history[-1].kind, "transfer_out")
        self.assertEqual(b.history[-1].kind, "transfer_in")

    def test_history_is_a_copy_and_immutable_records(self):
        w = Wallet()
        w.deposit("USD", 1)
        history = w.history
        history.clear()
        self.assertEqual(len(w.history), 1)
        with self.assertRaises(AttributeError):
            w.history[0].amount = 5
        self.assertEqual(w.history[0], ("deposit", "USD", Decimal("1")))

    def test_convert_rounds_half_even_and_is_atomic(self):
        w = Wallet()
        w.deposit("USD", 100)
        w.convert("USD", "EUR", "10.00", "0.925")
        self.assertEqual(w.balance("EUR"), Decimal("9.25"))
        w.convert("USD", "EUR", "0.10", "0.125")
        self.assertEqual(w.balance("EUR"), Decimal("9.26"))
        with self.assertRaises(InsufficientFunds):
            w.convert("USD", "EUR", 1000, 1)
        self.assertEqual(w.balance("USD"), Decimal("89.90"))

    def test_no_float_artifacts(self):
        w = Wallet()
        for _ in range(10):
            w.deposit("USD", "0.10")
        self.assertEqual(w.balance("USD"), Decimal("1.00"))
