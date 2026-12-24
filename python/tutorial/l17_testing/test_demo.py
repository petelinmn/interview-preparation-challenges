"""Примеры к уроку 17. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l17_testing.test_demo -v
"""
import argparse
import logging
import os
import random
import time
import unittest
from unittest.mock import MagicMock, Mock, call, create_autospec, patch


class Repo:
    def get(self, user_id):
        raise NotImplementedError

    def save(self, user):
        raise NotImplementedError


class Demo(unittest.TestCase):
    def setUp(self):
        self.log = []
        self.addCleanup(self.log.append, "cleanup")  # выполнится после теста, даже при падении

    def test_assertions_and_subtests(self):
        for a, b, expected in [(1, 2, 3), (0, 0, 0), (-1, 1, 0)]:
            with self.subTest(a=a, b=b):  # каждый набор данных репортится отдельно
                self.assertEqual(a + b, expected)
        self.assertAlmostEqual(0.1 + 0.2, 0.3)
        self.assertIn(2, [1, 2])
        self.assertIsNone(None)
        self.assertCountEqual([1, 2, 2], [2, 1, 2])  # равенство без учёта порядка
        with self.assertRaisesRegex(ValueError, "invalid literal"):
            int("x")

    def test_mock_basics(self):
        m = Mock()
        m.get.return_value = {"name": "Ann"}
        self.assertEqual(m.get(7), {"name": "Ann"})
        m.get.assert_called_once_with(7)
        self.assertEqual(m.get.call_count, 1)
        self.assertEqual(m.get.call_args, call(7))
        m.other_method()  # любой атрибут существует (опечатки не ловятся!)
        m.save.assert_not_called()

    def test_side_effect(self):
        m = Mock(side_effect=[1, ValueError("boom"), 3])
        self.assertEqual(m(), 1)
        with self.assertRaises(ValueError):
            m()
        self.assertEqual(m(), 3)
        doubling = Mock(side_effect=lambda x: x * 2)
        self.assertEqual(doubling(21), 42)

    def test_spec_protects_from_typos(self):
        repo = create_autospec(Repo, instance=True)
        repo.get.return_value = "u"
        self.assertEqual(repo.get(1), "u")
        with self.assertRaises(AttributeError):
            repo.gett(1)  # опечатка
        with self.assertRaises(TypeError):
            repo.get()  # сигнатура проверяется

    def test_magicmock_supports_dunder_methods(self):
        m = MagicMock()
        m.__len__.return_value = 3
        m.__getitem__.return_value = "x"
        self.assertEqual((len(m), m[0]), (3, "x"))

    def test_patch(self):
        with patch("os.getcwd", return_value="/fake"):
            self.assertEqual(os.getcwd(), "/fake")
        self.assertNotEqual(os.getcwd(), "/fake")  # вне with — настоящее
        with patch.object(random, "random", return_value=0.5):
            self.assertEqual(random.random(), 0.5)
        with patch.object(time, "time", return_value=100.0):
            self.assertEqual(time.time(), 100.0)

    def test_patch_dict_environment(self):
        with patch.dict(os.environ, {"TUTORIAL_X": "1"}):
            self.assertEqual(os.environ["TUTORIAL_X"], "1")
        self.assertNotIn("TUTORIAL_X", os.environ)  # восстановлено

    def test_dependency_injection_instead_of_patch(self):
        def is_morning(clock):
            return clock().hour < 12

        from datetime import datetime

        self.assertTrue(is_morning(lambda: datetime(2024, 1, 1, 8)))
        self.assertFalse(is_morning(lambda: datetime(2024, 1, 1, 15)))

    def test_assert_logs(self):
        with self.assertLogs("tutorial.demo", level="WARNING") as cm:
            logging.getLogger("tutorial.demo").warning("careful %s", 1)
        self.assertEqual(cm.output, ["WARNING:tutorial.demo:careful 1"])

    def test_cleanup_hooks_exist(self):
        self.assertEqual(self.log, [])  # cleanup ещё не выполнился: он после теста

    @unittest.skipIf(os.name == "nt", "пример условного пропуска: только не Windows")
    def test_skip_example(self):
        self.assertTrue(True)

    def test_argparse_with_custom_error(self):
        class QuietParser(argparse.ArgumentParser):
            def error(self, message):  # по умолчанию: печать и sys.exit(2)
                raise ValueError(message)

        parser = QuietParser(prog="demo")
        parser.add_argument("name")
        parser.add_argument("--count", type=int, default=1)
        parser.add_argument("-v", "--verbose", action="store_true")
        ns = parser.parse_args(["bob", "--count", "3", "-v"])
        self.assertEqual((ns.name, ns.count, ns.verbose), ("bob", 3, True))
        with self.assertRaises(ValueError):
            parser.parse_args([])  # нет обязательного аргумента

    def test_module_facts(self):
        import math

        self.assertEqual(math.__name__, "math")  # у импортированного модуля имя — его путь, а не "__main__"
        self.assertIn("unittest", __import__("sys").modules)  # кэш импортов


if __name__ == "__main__":
    unittest.main()
