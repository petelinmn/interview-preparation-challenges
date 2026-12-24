import asyncio
import unittest

from . import Broadcaster


async def collect(sub, n):
    return [await sub.__anext__() for _ in range(n)]


class BroadcasterTests(unittest.IsolatedAsyncioTestCase):
    async def test_every_subscriber_gets_every_message_in_order(self):
        b = Broadcaster()
        async with b.subscribe() as one, b.subscribe() as two:
            self.assertEqual(b.publish("a"), 2)
            b.publish("b")
            self.assertEqual(await collect(one, 2), ["a", "b"])
            self.assertEqual(await collect(two, 2), ["a", "b"])

    async def test_publish_without_subscribers(self):
        self.assertEqual(Broadcaster().publish("x"), 0)

    async def test_waiting_consumer_is_woken(self):
        b = Broadcaster()
        async with b.subscribe() as sub:
            task = asyncio.ensure_future(sub.__anext__())
            await asyncio.sleep(0)
            self.assertFalse(task.done())
            b.publish("hello")
            self.assertEqual(await asyncio.wait_for(task, 1), "hello")

    async def test_slow_subscriber_drops_oldest(self):
        b = Broadcaster(maxsize=3)
        async with b.subscribe() as slow:
            for i in range(10):
                b.publish(i)
            self.assertEqual(slow.dropped, 7)
            self.assertEqual(await collect(slow, 3), [7, 8, 9])

    async def test_slow_subscriber_does_not_affect_others(self):
        b = Broadcaster(maxsize=2)
        async with b.subscribe() as slow, b.subscribe() as fast:
            for i in range(5):
                b.publish(i)
                self.assertEqual(await fast.__anext__(), i)
            self.assertEqual(fast.dropped, 0)
            self.assertEqual(slow.dropped, 3)

    async def test_close_lets_subscribers_drain_then_stops(self):
        b = Broadcaster()
        sub = b.subscribe()
        b.publish(1)
        b.publish(2)
        b.close()
        self.assertEqual([m async for m in sub], [1, 2])

    async def test_close_wakes_waiting_consumers(self):
        b = Broadcaster()
        sub = b.subscribe()

        async def consume():
            return [m async for m in sub]

        task = asyncio.ensure_future(consume())
        await asyncio.sleep(0)
        b.publish("x")
        await asyncio.sleep(0)
        b.close()
        self.assertEqual(await asyncio.wait_for(task, 1), ["x"])

    async def test_closed_broadcaster_rejects_use(self):
        b = Broadcaster()
        b.close()
        with self.assertRaises(RuntimeError):
            b.publish(1)
        with self.assertRaises(RuntimeError):
            b.subscribe()

    async def test_leaving_the_context_unsubscribes(self):
        b = Broadcaster()
        async with b.subscribe():
            self.assertEqual(b.subscribers, 1)
        self.assertEqual(b.subscribers, 0)
        self.assertEqual(b.publish("x"), 0)

    async def test_early_break_and_exception_still_unsubscribe(self):
        b = Broadcaster()
        with self.assertRaises(KeyError):
            async with b.subscribe() as sub:
                b.publish(1)
                async for _ in sub:
                    raise KeyError("stop")
        self.assertEqual(b.subscribers, 0)
