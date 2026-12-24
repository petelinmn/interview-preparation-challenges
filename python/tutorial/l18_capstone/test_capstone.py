import unittest
from decimal import Decimal

from . import InsufficientStock, Inventory, UnknownItem, format_money, run_script


class FormatMoneyTests(unittest.TestCase):
    def test_cases(self):
        cases = [
            (Decimal("0.005"), "0.01"),
            (Decimal("2"), "2.00"),
            (Decimal("1.5"), "1.50"),
            (Decimal("1.005"), "1.01"),
            (Decimal("0.004"), "0.00"),
            (Decimal("-1.5"), "-1.50"),
            (Decimal("1234.5"), "1234.50"),
            (Decimal("0"), "0.00"),
        ]
        for value, want in cases:
            with self.subTest(value=value):
                self.assertEqual(format_money(value), want)


class InventoryTests(unittest.TestCase):
    def test_add_and_items_sorted_and_normalised(self):
        inv = Inventory()
        inv.add("  Pear ", 2, "2")
        inv.add("apple", 3, Decimal("1.50"))
        self.assertEqual(inv.items(), [("apple", 3, Decimal("1.50")), ("pear", 2, Decimal("2"))])

    def test_add_existing_sums_quantity_and_replaces_price(self):
        inv = Inventory()
        inv.add("apple", 3, "1.50")
        inv.add("APPLE", 2, "2.00")
        self.assertEqual(inv.items(), [("apple", 5, Decimal("2.00"))])

    def test_price_types(self):
        inv = Inventory()
        inv.add("a", 1, 2)
        inv.add("b", 1, 0.1)  # float через строку: ровно 0.1
        inv.add("c", 1, "3.25")
        inv.add("d", 1, Decimal("0"))
        self.assertEqual([p for _, _, p in inv.items()], [Decimal(2), Decimal("0.1"), Decimal("3.25"), Decimal(0)])

    def test_invalid_add(self):
        inv = Inventory()
        bad_calls = [
            ("x", 0, "1", "quantity must be positive"),
            ("x", -1, "1", "quantity must be positive"),
            ("x", 1.5, "1", "quantity must be positive"),
            ("x", True, "1", "quantity must be positive"),
            ("x", 1, "abc", "invalid price: abc"),
            ("x", 1, "nan", "invalid price: nan"),
            ("x", 1, "inf", "invalid price: inf"),
            ("x", 1, "-0.01", "price must not be negative"),
            ("  ", 1, "1", "empty name"),
        ]
        for name, qty, price, message in bad_calls:
            with self.subTest(name=name, qty=qty, price=price):
                with self.assertRaises(ValueError) as ctx:
                    inv.add(name, qty, price)
                self.assertEqual(str(ctx.exception), message)
        self.assertEqual(inv.items(), [])  # ничего не добавилось

    def test_remove(self):
        inv = Inventory()
        inv.add("apple", 5, "1")
        inv.remove("Apple", 2)
        self.assertEqual(inv.items(), [("apple", 3, Decimal(1))])
        inv.remove("apple", 3)
        self.assertEqual(inv.items(), [])  # остаток 0 -> товар удалён

    def test_remove_errors(self):
        inv = Inventory()
        inv.add("apple", 1, "1")
        with self.assertRaises(UnknownItem) as ctx:
            inv.remove("kiwi", 1)
        self.assertEqual(str(ctx.exception), "unknown item: kiwi")
        with self.assertRaises(InsufficientStock) as ctx:
            inv.remove("apple", 5)
        self.assertEqual(str(ctx.exception), "not enough apple: have 1, need 5")
        for bad in (0, -2):
            with self.subTest(qty=bad), self.assertRaises(ValueError):
                inv.remove("apple", bad)
        self.assertEqual(inv.items(), [("apple", 1, Decimal(1))])  # состояние не испорчено

    def test_total(self):
        inv = Inventory()
        self.assertEqual(inv.total(), Decimal(0))
        inv.add("apple", 3, "1.50")
        inv.add("pear", 2, "2")
        self.assertEqual(inv.total(), Decimal("8.50"))
        inv.add("tenth", 3, "0.1")
        self.assertEqual(inv.total(), Decimal("8.80"))  # без накопления погрешности float

    def test_items_returns_a_snapshot(self):
        inv = Inventory()
        inv.add("apple", 1, "1")
        snapshot = inv.items()
        snapshot.clear()
        self.assertEqual(len(inv.items()), 1)

    def test_instances_are_independent(self):
        a, b = Inventory(), Inventory()
        a.add("x", 1, "1")
        self.assertEqual(b.items(), [])


class RunScriptTests(unittest.TestCase):
    def test_happy_path(self):
        script = """
        # демо
        add apple 3 1.50
        add Pear 2 2
        list
        remove apple 1
        total
        """
        self.assertEqual(run_script(script), ["apple x3 @ 1.50", "pear x2 @ 2.00", "total: 7.00"])

    def test_empty_script_and_comments(self):
        self.assertEqual(run_script(""), [])
        self.assertEqual(run_script("\n# only a comment\n   \n"), [])
        self.assertEqual(run_script("list"), [])
        self.assertEqual(run_script("total"), ["total: 0.00"])

    def test_commands_are_case_insensitive(self):
        self.assertEqual(run_script("ADD Apple 1 2\nLIST\nTOTAL"), ["apple x1 @ 2.00", "total: 2.00"])

    def test_errors_do_not_stop_the_script(self):
        script = "\n".join(
            [
                "add apple 1 1",  # 1
                "remove kiwi 1",  # 2
                "remove apple 5",  # 3
                "add apple x 1",  # 4
                "add apple 1",  # 5
                "fly away",  # 6
                "add pear 1 abc",  # 7
                "add pear 0 1",  # 8
                "total",  # 9
            ]
        )
        self.assertEqual(
            run_script(script),
            [
                "error line 2: unknown item: kiwi",
                "error line 3: not enough apple: have 1, need 5",
                "error line 4: invalid quantity: x",
                "error line 5: usage: add NAME QTY PRICE",
                "error line 6: unknown command: fly",
                "error line 7: invalid price: abc",
                "error line 8: quantity must be positive",
                "total: 1.00",
            ],
        )

    def test_usage_for_every_command(self):
        got = run_script("remove a\ntotal extra\nlist now\nadd a 1 1 1\nremove a 1 2")
        self.assertEqual(
            got,
            [
                "error line 1: usage: remove NAME QTY",
                "error line 2: usage: total",
                "error line 3: usage: list",
                "error line 4: usage: add NAME QTY PRICE",
                "error line 5: usage: remove NAME QTY",
            ],
        )

    def test_line_numbers_count_blank_and_comment_lines(self):
        self.assertEqual(run_script("\n# c\n\nremove a 1"), ["error line 4: unknown item: a"])

    def test_rounding_in_output(self):
        self.assertEqual(run_script("add a 1 0.005\nlist\ntotal"), ["a x1 @ 0.01", "total: 0.01"])

    def test_scripts_do_not_share_state(self):
        run_script("add a 1 1")
        self.assertEqual(run_script("list"), [])

    def test_removing_everything_removes_from_list(self):
        self.assertEqual(run_script("add a 2 1\nremove a 2\nlist\ntotal"), ["total: 0.00"])

    def test_windows_line_endings(self):
        self.assertEqual(run_script("add a 1 1\r\nlist\r\n"), ["a x1 @ 1.00"])


if __name__ == "__main__":
    unittest.main()
