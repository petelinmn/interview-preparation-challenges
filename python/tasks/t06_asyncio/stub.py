"""
Задача 6: asyncio — ограниченный параллелизм и таймауты

Контекст. Сервис опрашивает много внешних адресов. Запускать всё сразу нельзя
(перегрузим клиента и сервер), последовательно — слишком медленно.

Требования:
  1. async def gather_limited(factories, limit) -> list: factories — список
     функций без аргументов, каждая возвращает корутину. Выполняет их с не более
     чем `limit` одновременно. Результаты — в порядке factories (не в порядке
     завершения). limit < 1 -> ValueError. Если одна корутина падает, остальные
     отменяются, исключение пробрасывается.
  2. async def first_success(factories) -> результат первой успешно
     завершившейся корутины; остальные отменяются. Если все упали —
     ExceptionGroup... для простоты: пробрасывается ПОСЛЕДНЕЕ исключение
     (по порядку завершения). Пустой список -> ValueError.
  3. async def with_timeout(factory, seconds, default) -> результат корутины или
     default, если она не уложилась в seconds (корутина при этом отменяется).
     Исключения самой корутины пробрасываются.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Нужен ли прогресс? Что делать с
    частичными результатами? Версия Python — есть ли TaskGroup и asyncio.timeout?)
  - Чем asyncio.gather отличается от TaskGroup? Что происходит с остальными
    задачами при исключении?
  - Что произойдёт, если внутри async-функции вызвать time.sleep или
    requests.get? Как выносят блокирующий код (to_thread, run_in_executor)?
  - Почему отмена — это исключение CancelledError и почему его нельзя глотать?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t06

Подсказки, если застрянешь (читай по одной):
  1. asyncio.Semaphore(limit) и async with sem: внутри обёртки над фабрикой.
  2. asyncio.TaskGroup (3.11+) отменяет соседей при ошибке.
  3. asyncio.wait(tasks, return_when=FIRST_COMPLETED) в цикле для first_success.
"""
import asyncio  # noqa: F401


async def gather_limited(factories, limit):
    raise NotImplementedError


async def first_success(factories):
    raise NotImplementedError


async def with_timeout(factory, seconds, default):
    raise NotImplementedError
