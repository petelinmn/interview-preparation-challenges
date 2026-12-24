import unittest

from . import EventBus


class EventBusTests(unittest.TestCase):
    def test_publish_calls_in_subscription_order(self):
        bus, calls = EventBus(), []
        bus.subscribe("e", lambda x: calls.append(("a", x)))
        bus.subscribe("e", lambda x: calls.append(("b", x)))
        self.assertEqual(bus.publish("e", 1), 2)
        self.assertEqual(calls, [("a", 1), ("b", 1)])

    def test_kwargs_are_passed(self):
        bus, got = EventBus(), []
        bus.subscribe("e", lambda *a, **k: got.append((a, k)))
        bus.publish("e", 1, 2, x=3)
        self.assertEqual(got, [((1, 2), {"x": 3})])

    def test_no_subscribers(self):
        self.assertEqual(EventBus().publish("nothing"), 0)

    def test_unsubscribe_and_idempotence(self):
        bus, calls = EventBus(), []
        off = bus.subscribe("e", lambda: calls.append(1))
        off()
        off()
        bus.publish("e")
        self.assertEqual((calls, bus.handlers("e")), ([], 0))

    def test_same_handler_twice_is_called_twice_and_unsubscribed_separately(self):
        bus, calls = EventBus(), []

        def handler():
            calls.append(1)

        off1 = bus.subscribe("e", handler)
        bus.subscribe("e", handler)
        bus.publish("e")
        off1()
        bus.publish("e")
        self.assertEqual(len(calls), 3)

    def test_error_isolated_and_recorded(self):
        bus, calls = EventBus(), []

        def bad():
            raise ValueError("x")

        bus.subscribe("e", bad)
        bus.subscribe("e", lambda: calls.append("ok"))
        self.assertEqual(bus.publish("e"), 1)
        self.assertEqual(calls, ["ok"])
        self.assertEqual(len(bus.errors), 1)
        event, handler, error = bus.errors[0]
        self.assertEqual((event, handler), ("e", bad))
        self.assertIsInstance(error, ValueError)

    def test_unsubscribe_during_publish_does_not_skip_others(self):
        bus, calls = EventBus(), []
        holder = {}
        holder["off"] = bus.subscribe("e", lambda: (calls.append("a"), holder["off"]()))
        bus.subscribe("e", lambda: calls.append("b"))
        bus.publish("e")
        bus.publish("e")
        self.assertEqual(calls, ["a", "b", "b"])

    def test_once(self):
        bus, calls = EventBus(), []
        bus.once("e", lambda: calls.append(1))
        bus.publish("e")
        bus.publish("e")
        self.assertEqual(calls, [1])
        self.assertEqual(bus.handlers("e"), 0)

    def test_once_with_reentrant_publish_fires_once(self):
        bus, calls = EventBus(), []

        def handler():
            calls.append(1)
            bus.publish("e")

        bus.once("e", handler)
        bus.publish("e")
        self.assertEqual(calls, [1])

    def test_events_are_independent(self):
        bus, calls = EventBus(), []
        bus.subscribe("a", lambda: calls.append("a"))
        bus.publish("b")
        self.assertEqual(calls, [])
