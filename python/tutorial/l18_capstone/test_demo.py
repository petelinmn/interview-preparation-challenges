"""Примеры к уроку 18 (приёмы, нужные в проекте). Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l18_capstone.test_demo -v
"""
import unittest
from decimal import ROUND_HALF_UP, Decimal, InvalidOperation


class Demo(unittest.TestCase):
    def test_decimal_for_money(self):
        self.assertNotEqual(0.1 + 0.2, 0.3)  # float для денег не годится
        self.assertEqual(Decimal("0.1") + Decimal("0.2"), Decimal("0.3"))
        self.assertEqual(Decimal(str(0.1)), Decimal("0.1"))  # float через строку
        self.assertNotEqual(Decimal(0.1), Decimal("0.1"))  # Decimal(float) тащит двоичную погрешность
        self.assertEqual(Decimal("1.50") * 3, Decimal("4.50"))

    def test_rounding(self):
        value = Decimal("0.005")
        self.assertEqual(f"{value:.2f}", "0.00")  # банковское округление (половина к чётному)
        self.assertEqual(str(value.quantize(Decimal("0.01"), rounding=ROUND_HALF_UP)), "0.01")
        self.assertEqual(str(Decimal("2").quantize(Decimal("0.01"))), "2.00")

    def test_invalid_and_non_finite(self):
        with self.assertRaises(InvalidOperation):
            Decimal("abc")
        self.assertFalse(Decimal("nan").is_finite())
        self.assertFalse(Decimal("inf").is_finite())
        self.assertTrue(Decimal("-1") < 0)

    def test_exception_hierarchy_and_chaining(self):
        class AppError(Exception):
            pass

        class NotFound(AppError):
            pass

        try:
            raise NotFound("x")
        except AppError as e:  # ловим по базовому классу
            self.assertIsInstance(e, NotFound)
        self.assertEqual(str(NotFound("unknown item: kiwi")), "unknown item: kiwi")

    def test_line_dispatch_table(self):
        handlers = {"add": lambda args: f"add{args}", "list": lambda args: "list"}
        line = "ADD apple 3"
        cmd, *args = line.split()
        self.assertEqual(handlers[cmd.lower()](args), "add['apple', '3']")
        self.assertIsNone(handlers.get("fly"))

    def test_enumerate_for_line_numbers(self):
        text = "a\n\n# c\nd"
        numbered = [(n, line) for n, line in enumerate(text.splitlines(), start=1) if line and not line.startswith("#")]
        self.assertEqual(numbered, [(1, "a"), (4, "d")])


if __name__ == "__main__":
    unittest.main()
