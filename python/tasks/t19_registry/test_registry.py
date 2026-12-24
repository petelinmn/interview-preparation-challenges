import unittest

from . import Exporter, UnknownFormat


class RegistryTests(unittest.TestCase):
    def test_builtin_formats_are_registered(self):
        self.assertTrue({"csv", "json"} <= set(Exporter.formats()))
        self.assertEqual(Exporter.formats(), sorted(Exporter.formats()))

    def test_create_passes_options(self):
        exporter = Exporter.create("json", indent=2)
        self.assertEqual(exporter.export({"a": 1}), '{\n  "a": 1\n}')
        self.assertEqual(Exporter.create("json").export({"a": [1, 2]}), '{"a": [1, 2]}')

    def test_unknown_format(self):
        with self.assertRaisesRegex(UnknownFormat, "xml"):
            Exporter.create("xml")
        with self.assertRaises(KeyError):
            Exporter.create("xml")

    def test_new_subclass_registers_itself(self):
        class Yaml(Exporter, format="test-yaml"):
            def export(self, data):
                return "yaml"

        self.assertIn("test-yaml", Exporter.formats())
        self.assertIsInstance(Exporter.create("test-yaml"), Yaml)

    def test_duplicate_format_is_rejected(self):
        with self.assertRaisesRegex(ValueError, "duplicate"):
            class Another(Exporter, format="json"):
                pass

    def test_intermediate_class_without_format_is_not_registered(self):
        before = Exporter.formats()

        class Base(Exporter):
            pass

        self.assertEqual(Exporter.formats(), before)

        class Leaf(Base, format="test-leaf"):
            pass

        self.assertIn("test-leaf", Exporter.formats())

    def test_csv(self):
        rows = [{"id": 1, "name": "a,b"}, {"id": 2, "name": "c"}]
        self.assertEqual(Exporter.create("csv").export(rows), 'id,name\n1,"a,b"\n2,c\n')
        self.assertEqual(Exporter.create("csv", delimiter=";").export(rows), 'id;name\n1;a,b\n2;c\n')
        self.assertEqual(Exporter.create("csv").export([]), "")

    def test_json_keeps_unicode(self):
        self.assertEqual(Exporter.create("json").export({"k": "привет"}), '{"k": "привет"}')
