import json
import math
import unittest

from . import (
    CaseInsensitiveDict,
    Cat,
    Circle,
    Cow,
    Dog,
    JsonMixin,
    Rectangle,
    Shape,
    Square,
    User,
    chorus,
    render_all,
)


class ShapeTests(unittest.TestCase):
    def test_circle(self):
        c = Circle(2)
        self.assertIsInstance(c, Shape)
        self.assertAlmostEqual(c.area(), 4 * math.pi)
        self.assertAlmostEqual(c.perimeter(), 4 * math.pi)
        self.assertEqual(c.r, 2)

    def test_rectangle(self):
        r = Rectangle(3, 4)
        self.assertEqual((r.area(), r.perimeter(), r.w, r.h), (12, 14, 3, 4))

    def test_square_is_a_rectangle(self):
        s = Square(5)
        self.assertIsInstance(s, Rectangle)
        self.assertEqual((s.area(), s.perimeter()), (25, 20))
        self.assertEqual((s.w, s.h), (5, 5))
        self.assertIs(Square.area, Rectangle.area)  # не переопределяем

    def test_validation(self):
        with self.assertRaises(ValueError):
            Circle(-1)
        with self.assertRaises(ValueError):
            Rectangle(-1, 2)
        with self.assertRaises(ValueError):
            Rectangle(2, -1)
        with self.assertRaises(ValueError):
            Square(-3)
        Circle(0)  # граница допустима

    def test_describe_comes_from_base(self):
        self.assertEqual(Rectangle(2, 3).describe(), "Rectangle: area=6.00, perimeter=10.00")
        self.assertEqual(Square(2).describe(), "Square: area=4.00, perimeter=8.00")
        self.assertTrue(Circle(1).describe().startswith("Circle: area=3.14"))


class AnimalTests(unittest.TestCase):
    def test_speak(self):
        self.assertEqual(Dog("Rex").speak(), "Rex says woof")
        self.assertEqual(Cat("Tom").speak(), "Tom says meow")
        self.assertEqual(Cow().speak(), "Cow says moo")
        self.assertEqual(Cow().name, "Cow")

    def test_chorus_with_mixed_types(self):
        self.assertEqual(chorus([Dog("Rex"), Cat("Tom"), Cow()]), "Rex says woof; Tom says meow; Cow says moo")
        self.assertEqual(chorus([]), "")

    def test_chorus_is_duck_typed(self):
        class Parrot:
            def speak(self):
                return "hello"

        self.assertEqual(chorus([Parrot(), Dog("Rex")]), "hello; Rex says woof")

    def test_chorus_accepts_generators(self):
        self.assertEqual(chorus(d for d in [Cow()]), "Cow says moo")


class RenderTests(unittest.TestCase):
    def test_render_unrelated_classes(self):
        class Button:
            def draw(self):
                return "[ok]"

        class Label:
            def draw(self):
                return "text"

        self.assertEqual(render_all([Button(), Label(), Button()]), "[ok]\ntext\n[ok]")
        self.assertEqual(render_all([]), "")
        self.assertEqual(render_all([Label()]), "text")


class JsonMixinTests(unittest.TestCase):
    def test_public_attributes_only(self):
        u = User("ann", 30)
        data = json.loads(u.to_json())
        self.assertEqual(data, {"age": 30, "name": "ann"})

    def test_keys_sorted(self):
        self.assertEqual(User("ann", 30).to_json(), '{"age": 30, "name": "ann"}')

    def test_mixin_is_reusable(self):
        class Point(JsonMixin):
            def __init__(self):
                self.x = 1

        self.assertEqual(Point().to_json(), '{"x": 1}')



class CaseInsensitiveDictTests(unittest.TestCase):
    def test_set_get_contains_delete(self):
        d = CaseInsensitiveDict()
        d["Key"] = 1
        self.assertEqual(d["KEY"], 1)
        self.assertEqual(d["key"], 1)
        self.assertIn("kEy", d)
        self.assertNotIn("other", d)
        del d["KEY"]
        self.assertNotIn("key", d)
        self.assertEqual(len(d), 0)

    def test_missing_key_raises(self):
        with self.assertRaises(KeyError):
            CaseInsensitiveDict()["x"]

    def test_get_and_default(self):
        d = CaseInsensitiveDict({"A": 1})
        self.assertEqual(d.get("a"), 1)
        self.assertEqual(d.get("zzz", 5), 5)
        self.assertIsNone(d.get("zzz"))

    def test_constructor_and_update_normalise_keys(self):
        d = CaseInsensitiveDict({"Content-Type": "text"})
        d.update({"ACCEPT": "all"}, Host="h")
        self.assertEqual(sorted(d), ["accept", "content-type", "host"])
        self.assertEqual(d["HOST"], "h")

    def test_overwrite_with_other_case(self):
        d = CaseInsensitiveDict()
        d["a"] = 1
        d["A"] = 2
        self.assertEqual(len(d), 1)
        self.assertEqual(d["a"], 2)


if __name__ == "__main__":
    unittest.main()
