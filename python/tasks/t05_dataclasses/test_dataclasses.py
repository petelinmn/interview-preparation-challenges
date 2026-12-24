import dataclasses
import unittest

from . import Inventory, Product


def make(sku="A1", name="Cup", price=100, **kw):
    return Product(sku, name, price, **kw)


class ProductTests(unittest.TestCase):
    def test_defaults_and_normalization(self):
        p = make(sku="  ab-1 ")

        self.assertEqual(p.sku, "AB-1")
        self.assertEqual(p.tags, [])
        self.assertEqual(p.quantity, 0)

    def test_tags_default_is_not_shared(self):
        a, b = make(), make(sku="B")
        a.tags.append("x")

        self.assertEqual(b.tags, [])

    def test_validation(self):
        for kwargs in [
            dict(sku="  "),
            dict(name=" "),
            dict(price=-1),
            dict(quantity=-1),
        ]:
            with self.subTest(kwargs=kwargs):
                with self.assertRaises(ValueError):
                    make(**kwargs)

    def test_is_a_dataclass_with_value_equality(self):
        self.assertTrue(dataclasses.is_dataclass(Product))
        self.assertEqual(make(sku=" a1 ").sku, "A1")
        self.assertEqual(make(), make())
        self.assertNotEqual(make(), make(name="Mug"))

    def test_from_dict_ignores_unknown_keys(self):
        p = Product.from_dict({"sku": "x", "name": "N", "price_cents": 5, "color": "red", "quantity": 2})

        self.assertEqual((p.sku, p.quantity), ("X", 2))

    def test_from_dict_reports_the_missing_field(self):
        with self.assertRaisesRegex(ValueError, "price_cents"):
            Product.from_dict({"sku": "x", "name": "N"})
        with self.assertRaisesRegex(ValueError, "sku"):
            Product.from_dict({"name": "N", "price_cents": 1})

    def test_to_dict_round_trip_and_copies_tags(self):
        p = make(tags=["a", "b"], quantity=3)
        data = p.to_dict()
        data["tags"].append("hacked")

        self.assertEqual(p.tags, ["a", "b"])
        self.assertEqual(Product.from_dict(p.to_dict()), p)
        self.assertEqual(
            p.to_dict(),
            {"sku": "A1", "name": "Cup", "price_cents": 100, "tags": ["a", "b"], "quantity": 3},
        )


class InventoryTests(unittest.TestCase):
    def test_add_new_and_merge_existing(self):
        inv = Inventory()
        inv.add(make(quantity=2, tags=["a", "b"]))
        inv.add(make(price=150, quantity=3, tags=["b", "c"]))

        item = inv.get("a1")
        self.assertEqual(item.quantity, 5)
        self.assertEqual(item.price_cents, 150)
        self.assertEqual(item.tags, ["a", "b", "c"])

    def test_remove(self):
        inv = Inventory()
        inv.add(make(quantity=5))

        inv.remove("a1", 2)

        self.assertEqual(inv.get("A1").quantity, 3)

    def test_remove_errors(self):
        inv = Inventory()
        inv.add(make(quantity=1))

        with self.assertRaises(ValueError):
            inv.remove("A1", 2)
        with self.assertRaises(KeyError):
            inv.remove("nope", 1)
        self.assertEqual(inv.get("A1").quantity, 1)

    def test_total_value(self):
        inv = Inventory()
        inv.add(make(sku="a", price=100, quantity=2))
        inv.add(make(sku="b", price=250, quantity=4))

        self.assertEqual(inv.total_value_cents(), 1200)
        self.assertEqual(Inventory().total_value_cents(), 0)

    def test_low_stock_sorted_and_strict(self):
        inv = Inventory()
        inv.add(make(sku="z", quantity=1))
        inv.add(make(sku="a", quantity=2))
        inv.add(make(sku="m", quantity=5))

        self.assertEqual(inv.low_stock(5), ["A", "Z"])
        self.assertEqual(inv.low_stock(1), [])

    def test_get_unknown_is_none(self):
        self.assertIsNone(Inventory().get("x"))
