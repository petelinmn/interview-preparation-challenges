"""
РЕШЕНИЕ задачи 21. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: ошибки (стоп или пропуск), порядок результатов, размер
очереди, потоковая выдача результатов вместо списка.

Разбор.
  - Ограниченная очередь даёт backpressure: быстрый producer не завалит память,
    он засыпает на put, пока воркеры не освободят место.
  - TaskGroup — структурированная конкурентность: при исключении в любой задаче
    остальные отменяются, ожидание завершается, ошибка поднимается наружу.
    Висящих задач не остаётся (у gather без обработки они остаются).
  - Завершение воркеров: producer после конца источника кладёт по sentinel на
    каждого воркера. Воркер читает до своего sentinel.
  - Порядок: вместе с элементом едет индекс; результаты пишутся в слот по
    индексу, поэтому порядок источника сохраняется при любом порядке завершения.
  - Если исключение случилось, а producer заблокирован на put — TaskGroup
    отменит и его (CancelledError в точке await put).
  - ExceptionGroup разворачиваем в первое исключение, чтобы вызывающий ловил
    свои типы (как в gather_limited).

Что спрашивают дальше: asyncio.Queue.join/task_done, as_completed, потоковая
выдача результатов (async generator), отмена по таймауту.
"""
import asyncio


async def _items(source):
    if hasattr(source, "__aiter__"):
        async for item in source:
            yield item
    else:
        for item in source:
            yield item


async def run_pipeline(source, handler, workers=3, queue_size=10):
    if workers < 1 or queue_size < 1:
        raise ValueError("workers and queue_size must be >= 1")
    queue = asyncio.Queue(maxsize=queue_size)
    results = {}

    async def producer():
        index = 0
        async for item in _items(source):
            await queue.put((index, item))
            index += 1
        for _ in range(workers):
            await queue.put(None)
        return index

    async def worker():
        while True:
            job = await queue.get()
            if job is None:
                return
            index, item = job
            results[index] = await handler(item)

    try:
        async with asyncio.TaskGroup() as group:
            group.create_task(producer())
            for _ in range(workers):
                group.create_task(worker())
    except ExceptionGroup as errors:
        raise errors.exceptions[0] from None
    return [results[i] for i in range(len(results))]
