"""Решение урока 16.

Разбор:
  * parallel_map: executor.map сохраняет порядок и перебрасывает первую ошибку при чтении.
  * SafeCounter: `with self._lock` вокруг чтения-изменения-записи.
  * threaded_pipeline: очередь с парами (индекс, элемент) создаётся ДО запуска потоков, поэтому
    рабочий завершается по queue.Empty (get_nowait). Результаты кладём по индексу (списки
    безопасны при записи в разные ячейки), ошибки — в словарь; после join берём минимальный индекс.
  * gather_limited: семафор создаётся внутри функции (привязка к текущему циклу), `async with sem`
    вокруг ЗАПУСКА корутины — поэтому нужны фабрики, а не готовые корутины.
  * first_success: as_completed отдаёт задачи по мере готовности; ошибки копим; в finally отменяем
    остальные и дожидаемся их через gather(return_exceptions=True), чтобы не оставлять «висящих» задач.
  * with_timeout: wait_for отменяет внутреннюю корутину по таймауту.
  * worker_pool: рабочие забирают (индекс, элемент) через get_nowait до исчерпания очереди.
  * countdown_async: async def с yield — асинхронный генератор; collect — async-включение.
"""
import asyncio
import queue
import threading
from concurrent.futures import ThreadPoolExecutor


def parallel_map(fn, items, workers=4):
    if workers < 1:
        raise ValueError("workers must be >= 1")
    with ThreadPoolExecutor(max_workers=workers) as ex:
        return list(ex.map(fn, items))


class SafeCounter:
    def __init__(self):
        self._value = 0
        self._lock = threading.Lock()

    def increment(self, n=1):
        with self._lock:
            self._value += n
            return self._value

    @property
    def value(self):
        with self._lock:
            return self._value


def threaded_pipeline(items, fn, workers=3):
    if workers < 1:
        raise ValueError("workers must be >= 1")
    items = list(items)
    jobs = queue.Queue()
    for pair in enumerate(items):
        jobs.put(pair)
    results = [None] * len(items)
    errors = {}

    def worker():
        while True:
            try:
                i, item = jobs.get_nowait()
            except queue.Empty:
                return
            try:
                results[i] = fn(item)
            except Exception as e:
                errors[i] = e

    threads = [threading.Thread(target=worker) for _ in range(min(workers, len(items)))]
    for t in threads:
        t.start()
    for t in threads:
        t.join()
    if errors:
        raise errors[min(errors)]
    return results


async def gather_limited(factories, limit):
    if limit < 1:
        raise ValueError("limit must be >= 1")
    sem = asyncio.Semaphore(limit)

    async def run(factory):
        async with sem:
            return await factory()

    return await asyncio.gather(*(run(f) for f in factories))


async def first_success(factories):
    if not factories:
        raise ValueError("no factories")
    tasks = [asyncio.ensure_future(f()) for f in factories]
    errors = []
    try:
        for finished in asyncio.as_completed(tasks):
            try:
                return await finished
            except Exception as e:
                errors.append(e)
        raise ExceptionGroup("all failed", errors)
    finally:
        for t in tasks:
            t.cancel()
        await asyncio.gather(*tasks, return_exceptions=True)


async def with_timeout(factory, seconds, default=None):
    try:
        return await asyncio.wait_for(factory(), seconds)
    except TimeoutError:
        return default


async def worker_pool(items, fn, workers=3):
    if workers < 1:
        raise ValueError("workers must be >= 1")
    items = list(items)
    jobs = asyncio.Queue()
    for pair in enumerate(items):
        jobs.put_nowait(pair)
    results = [None] * len(items)

    async def worker():
        while True:
            try:
                i, item = jobs.get_nowait()
            except asyncio.QueueEmpty:
                return
            results[i] = await fn(item)

    await asyncio.gather(*(worker() for _ in range(min(workers, len(items)))))
    return results


async def countdown_async(n):
    for i in range(n, 0, -1):
        await asyncio.sleep(0)
        yield i


async def collect(aiterable):
    return [x async for x in aiterable]
