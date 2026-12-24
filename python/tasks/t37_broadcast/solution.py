"""
РЕШЕНИЕ задачи 37. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: гарантии доставки, повторы для опоздавших, политика
переполнения (drop oldest / drop newest / block).

Разбор.
  - publish синхронный: он только кладёт в очередь подписчика, ничего не ждёт —
    поэтому его можно звать из любого места, а медленный потребитель не
    тормозит издателя. Платим потерей сообщений при переполнении (политика
    «drop oldest»: актуальные данные важнее старых — для курсов, статусов).
  - deque(maxlen=n) сама выбрасывает самое старое при добавлении в полную
    очередь — но тихо; поэтому перед добавлением проверяем длину и
    увеличиваем dropped.
  - Пробуждение ожидающего __anext__ — asyncio.Event: publish делает set(),
    потребитель после чтения очищает при пустой очереди.
  - close: помечаем закрытие и будим всех; потребитель сначала дочитывает остаток,
    затем получает StopAsyncIteration — без sentinel в очереди (иначе
    sentinel занял бы место и мог быть вытеснен).
  - async with гарантирует отписку даже при исключении или break.

Что спрашивают дальше: backpressure с блокировкой издателя, асинхронные
генераторы, Redis pub/sub и Kafka, at-least-once против at-most-once.
"""
import asyncio
from collections import deque


class Subscription:
    def __init__(self, broadcaster, maxsize):
        self._broadcaster = broadcaster
        self._queue = deque()
        self._maxsize = maxsize
        self._wakeup = asyncio.Event()
        self._closed = False
        self.dropped = 0

    def _put(self, message):
        if len(self._queue) >= self._maxsize:
            self._queue.popleft()
            self.dropped += 1
        self._queue.append(message)
        self._wakeup.set()

    def _close(self):
        self._closed = True
        self._wakeup.set()

    def __aiter__(self):
        return self

    async def __anext__(self):
        while not self._queue:
            if self._closed:
                raise StopAsyncIteration
            self._wakeup.clear()
            await self._wakeup.wait()
        return self._queue.popleft()

    async def __aenter__(self):
        return self

    async def __aexit__(self, *exc):
        self._broadcaster._remove(self)
        return False


class Broadcaster:
    def __init__(self, maxsize=10):
        if maxsize < 1:
            raise ValueError("maxsize must be >= 1")
        self._maxsize = maxsize
        self._subs = []
        self._closed = False

    @property
    def subscribers(self):
        return len(self._subs)

    def subscribe(self):
        if self._closed:
            raise RuntimeError("broadcaster is closed")
        sub = Subscription(self, self._maxsize)
        self._subs.append(sub)
        return sub

    def _remove(self, sub):
        if sub in self._subs:
            self._subs.remove(sub)

    def publish(self, message):
        if self._closed:
            raise RuntimeError("broadcaster is closed")
        for sub in self._subs:
            sub._put(message)
        return len(self._subs)

    def close(self):
        self._closed = True
        for sub in list(self._subs):
            sub._close()
