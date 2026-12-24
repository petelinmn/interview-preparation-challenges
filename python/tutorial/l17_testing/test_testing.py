import os
import unittest
from datetime import datetime
from unittest.mock import Mock, patch

from . import ReportService, greet_user, load_port, parse_cli


class GreetUserTests(unittest.TestCase):
    def test_known_user(self):
        get_user = Mock(return_value={"name": "Ann"})
        self.assertEqual(greet_user(get_user, 7), "Hello, Ann")
        get_user.assert_called_once_with(7)

    def test_unknown_user(self):
        get_user = Mock(return_value=None)
        self.assertEqual(greet_user(get_user, 1), "Hello, stranger")
        get_user.assert_called_once_with(1)

    def test_errors_propagate(self):
        with self.assertRaises(KeyError):
            greet_user(Mock(side_effect=KeyError("db")), 1)

    def test_works_with_plain_function(self):
        self.assertEqual(greet_user(lambda uid: {"name": f"u{uid}"}, 3), "Hello, u3")


class ReportServiceTests(unittest.TestCase):
    def setUp(self):
        self.users = {1: {"email": "a@x.io"}, 2: {"email": "b@x.io"}, 3: {"email": "c@x.io"}}
        self.repo = Mock()
        self.repo.get.side_effect = lambda uid: self.users.get(uid)
        self.mailer = Mock()
        self.clock = Mock(return_value=datetime(2024, 5, 1, 23, 59))
        self.service = ReportService(self.repo, self.mailer, self.clock)

    def test_sends_to_everyone(self):
        self.assertEqual(self.service.send_daily([1, 2]), (2, []))
        self.mailer.send.assert_any_call(to="a@x.io", subject="Report 2024-05-01")
        self.mailer.send.assert_any_call(to="b@x.io", subject="Report 2024-05-01")
        self.assertEqual(self.mailer.send.call_count, 2)

    def test_unknown_users_are_skipped_silently(self):
        self.assertEqual(self.service.send_daily([1, 99, 2]), (2, []))
        self.assertEqual(self.mailer.send.call_count, 2)

    def test_mail_failures_are_collected_and_processing_continues(self):
        self.mailer.send.side_effect = [None, RuntimeError("smtp"), None]
        self.assertEqual(self.service.send_daily([1, 2, 3]), (2, [2]))
        self.assertEqual(self.mailer.send.call_count, 3)

    def test_empty(self):
        self.assertEqual(self.service.send_daily([]), (0, []))
        self.mailer.send.assert_not_called()

    def test_clock_is_read_once_per_call(self):
        self.service.send_daily([1, 2, 3])
        self.clock.assert_called_once_with()
        self.service.send_daily([1])
        self.assertEqual(self.clock.call_count, 2)

    def test_subject_follows_the_clock(self):
        self.clock.return_value = datetime(2025, 12, 31, 0, 0)
        self.service.send_daily([1])
        self.mailer.send.assert_called_once_with(to="a@x.io", subject="Report 2025-12-31")

    def test_every_user_is_looked_up(self):
        self.service.send_daily([3, 1])
        self.assertEqual([c.args for c in self.repo.get.call_args_list], [(3,), (1,)])


class LoadPortTests(unittest.TestCase):
    def test_default(self):
        self.assertEqual(load_port({}), 8080)
        with patch.dict(os.environ):
            os.environ.pop("APP_PORT", None)
            self.assertEqual(load_port(), 8080)

    def test_from_explicit_mapping(self):
        self.assertEqual(load_port({"APP_PORT": "9000", "OTHER": "x"}), 9000)

    def test_reads_os_environ_at_call_time(self):
        with patch.dict(os.environ, {"APP_PORT": "1234"}):
            self.assertEqual(load_port(), 1234)
        with patch.dict(os.environ, {"APP_PORT": "4321"}):
            self.assertEqual(load_port(), 4321)

    def test_bounds(self):
        self.assertEqual(load_port({"APP_PORT": "1"}), 1)
        self.assertEqual(load_port({"APP_PORT": "65535"}), 65535)

    def test_invalid(self):
        for bad in ["abc", "0", "65536", "-1", "", "80.5"]:
            with self.subTest(value=bad), self.assertRaises(ValueError):
                load_port({"APP_PORT": bad})


class ParseCliTests(unittest.TestCase):
    def test_defaults(self):
        self.assertEqual(parse_cli(["apple"]), {"name": "apple", "qty": 1, "verbose": False, "tags": []})

    def test_all_options(self):
        got = parse_cli(["apple", "--qty", "5", "-v", "--tag", "a", "--tag", "b"])
        self.assertEqual(got, {"name": "apple", "qty": 5, "verbose": True, "tags": ["a", "b"]})

    def test_long_flag_and_equals_form(self):
        got = parse_cli(["--verbose", "--qty=3", "pear"])
        self.assertEqual((got["name"], got["qty"], got["verbose"]), ("pear", 3, True))

    def test_errors_are_value_errors_not_exit(self):
        for argv in ([], ["x", "--qty=0"], ["x", "--qty=abc"], ["x", "--unknown"], ["x", "--qty"], ["a", "b"]):
            with self.subTest(argv=argv):
                with self.assertRaises(ValueError):
                    parse_cli(argv)

    def test_tags_are_not_shared_between_calls(self):
        first = parse_cli(["x", "--tag", "a"])
        second = parse_cli(["x"])
        self.assertEqual(first["tags"], ["a"])
        self.assertEqual(second["tags"], [])
        second["tags"].append("mutated")
        self.assertEqual(parse_cli(["x"])["tags"], [])


if __name__ == "__main__":
    unittest.main()
