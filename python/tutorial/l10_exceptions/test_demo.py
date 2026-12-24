"""Примеры к уроку 10. Запуск с выводом:
py -3.13 -m unittest discover -t . -s tutorial -k l10_exceptions.test_demo -v
"""
import unittest


class AppError(Exception):
    def __init__(self, message, code=500):
        super().__init__(message)
        self.code = code


class Demo(unittest.TestCase):
    def test_try_except_else_finally(self):
        log = []

        def run(fn):
            try:
                result = fn()
            except ZeroDivisionError:
                log.append("except")
                return "error"
            else:
                log.append("else")  # только если не было исключения
                return result
            finally:
                log.append("finally")  # всегда

        self.assertEqual(run(lambda: 10 // 2), 5)
        self.assertEqual(log, ["else", "finally"])
        log.clear()
        self.assertEqual(run(lambda: 1 // 0), "error")
        self.assertEqual(log, ["except", "finally"])

    def test_hierarchy_and_order_of_excepts(self):
        def which(exc):
            try:
                raise exc
            except KeyError:  # подкласс — раньше предка
                return "key"
            except LookupError:
                return "lookup"
            except (ValueError, TypeError):
                return "value-or-type"
            except Exception:
                return "other"

        self.assertEqual(which(KeyError("k")), "key")
        self.assertEqual(which(IndexError()), "lookup")
        self.assertEqual(which(TypeError()), "value-or-type")
        self.assertEqual(which(RuntimeError()), "other")
        self.assertTrue(issubclass(KeyError, LookupError) and issubclass(LookupError, Exception))

    def test_custom_exception_with_data(self):
        with self.assertRaises(AppError) as ctx:
            raise AppError("not found", code=404)
        self.assertEqual((str(ctx.exception), ctx.exception.code), ("not found", 404))

    def test_raise_from_keeps_the_cause(self):
        def load(text):
            try:
                return int(text)
            except ValueError as e:
                raise AppError("bad config", code=400) from e

        with self.assertRaises(AppError) as ctx:
            load("x")
        self.assertIsInstance(ctx.exception.__cause__, ValueError)

        def hide(text):
            try:
                return int(text)
            except ValueError:
                raise AppError("hidden") from None

        with self.assertRaises(AppError) as ctx2:
            hide("x")
        self.assertIsNone(ctx2.exception.__cause__)

    def test_reraise_with_bare_raise(self):
        seen = []

        def risky():
            raise KeyError("k")

        with self.assertRaises(KeyError):
            try:
                risky()
            except KeyError as e:
                seen.append(e.args[0])
                raise  # перебросили то же исключение
        self.assertEqual(seen, ["k"])

    def test_eafp_vs_lbyl(self):
        data = {"a": 1}
        self.assertEqual(data.get("b", 0), 0)  # лучше всего
        try:
            value = data["b"]
        except KeyError:
            value = 0
        self.assertEqual(value, 0)

    def test_return_in_finally_swallows_exceptions(self):
        def bad():
            try:
                raise ValueError("lost")
            finally:
                return "swallowed"  # noqa: B012

        self.assertEqual(bad(), "swallowed")  # исключение исчезло: так делать нельзя

    def test_exception_groups(self):
        with self.assertRaises(ExceptionGroup) as ctx:
            raise ExceptionGroup("many", [ValueError("a"), TypeError("b")])
        values, others = ctx.exception.split(ValueError)
        self.assertEqual(len(values.exceptions), 1)
        self.assertEqual(len(others.exceptions), 1)

    def test_assertRaisesRegex_and_context(self):
        with self.assertRaisesRegex(ValueError, "invalid literal"):
            int("abc")
        try:
            try:
                1 / 0
            except ZeroDivisionError:
                raise RuntimeError("while handling")
        except RuntimeError as e:
            self.assertIsInstance(e.__context__, ZeroDivisionError)  # неявная цепочка

    def test_builtin_exception_types(self):
        for exc, trigger in [
            (TypeError, lambda: 1 + "a"),
            (ValueError, lambda: int("x")),
            (IndexError, lambda: [][0]),
            (KeyError, lambda: {}["k"]),
            (AttributeError, lambda: None.x),
            (ZeroDivisionError, lambda: 1 / 0),
        ]:
            with self.subTest(exc=exc.__name__), self.assertRaises(exc):
                trigger()


if __name__ == "__main__":
    unittest.main()
