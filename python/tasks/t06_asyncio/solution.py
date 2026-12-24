"""
РЕШЕНИЕ задачи 6. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру:
  - Версия Python: TaskGroup и asyncio.timeout есть с 3.11.
  - Нужны ли частичные результаты при ошибке? (gather(return_exceptions=True).)

Разбор.
  - Semaphore ограничивает число ОДНОВРЕМЕННО выполняющихся корутин, а задач
    создаётся столько же, сколько фабрик — создание задач дёшево, а ждут они
    у семафора. Для очень больших списков запускают фиксированное число
    воркеров, берущих из очереди.
  - TaskGroup — структурированная конкурентность: при исключении в одной задаче
    остальные отменяются, группа ждёт их завершения и бросает ExceptionGroup.
    Мы разворачиваем её в первое исключение, чтобы вызывающему было проще.
  - Порядок результатов обеспечиваем индексами: каждая задача пишет в свой слот.
  - first_success: asyncio.wait(FIRST_COMPLETED) в цикле, при успехе отменяем
    остальных и дожидаемся их отмены (иначе «висящие» задачи и предупреждения).
  - with_timeout: asyncio.timeout отменяет корутину и поднимает TimeoutError,
    который мы превращаем в default. Важно отличать наш таймаут от TimeoutError
    внутри корутины: поэтому оборачиваем только её выполнение через wait_for-подобный
    код; здесь корутина с собственным TimeoutError считается ошибкой, поэтому
    используем asyncio.wait с timeout, а не перехват TimeoutError.
  - CancelledError — BaseException: `except Exception` его не ловит, и это
    правильно; глотать его нельзя, иначе отмена перестанет работать.
  - time.sleep в async-коде блокирует весь event loop; блокирующее выносят в
    asyncio.to_thread.

Что обычно спрашивают дальше:
  - Чем asyncio отличается от потоков и multiprocessing, когда что брать (GIL)?
  - Как отдавать результаты по мере готовности (as_completed, очередь)?
"""
import asyncio


async def gather_limited(factories, limit):
    if limit < 1:
        raise ValueError("limit must be >= 1")
    semaphore = asyncio.Semaphore(limit)
    results = [None] * len(factories)

    async def run(index, factory):
        async with semaphore:
            results[index] = await factory()

    try:
        async with asyncio.TaskGroup() as group:
            for index, factory in enumerate(factories):
                group.create_task(run(index, factory))
    except ExceptionGroup as group_error:
        raise group_error.exceptions[0] from None
    return results


async def first_success(factories):
    if not factories:
        raise ValueError("no factories")
    tasks = {asyncio.ensure_future(factory()) for factory in factories}
    last_error = None
    try:
        while tasks:
            done, tasks = await asyncio.wait(tasks, return_when=asyncio.FIRST_COMPLETED)
            for task in done:
                if task.exception() is None:
                    return task.result()
                last_error = task.exception()
        raise last_error
    finally:
        for task in tasks:
            task.cancel()
        await asyncio.gather(*tasks, return_exceptions=True)


async def with_timeout(factory, seconds, default):
    task = asyncio.ensure_future(factory())
    try:
        done, _ = await asyncio.wait({task}, timeout=seconds)
        if done:
            return task.result()
        return default
    finally:
        if not task.done():
            task.cancel()
            await asyncio.gather(task, return_exceptions=True)
