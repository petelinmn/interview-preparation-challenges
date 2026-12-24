"""
Задача 21: asyncio — конвейер производитель/потребители

Контекст. Одна корутина выдаёт задания, несколько обрабатывают их параллельно,
результаты собираются. Нужен конвейер с ограниченной очередью (backpressure).

Требования:
  async def run_pipeline(source, handler, workers=3, queue_size=10) -> list
    source — обычный или асинхронный итератор элементов (поддержи оба:
             Iterable и AsyncIterable);
    handler — async функция item -> result;
    результаты возвращаются в порядке ИСТОЧНИКА (не завершения);
    одновременно выполняется не больше `workers` вызовов handler;
    в очереди не более queue_size ожидающих элементов (producer блокируется
    на put — backpressure);
    если handler бросает исключение — конвейер останавливается, остальные задачи
    отменяются, исключение пробрасывается (без зависших задач);
    workers < 1 или queue_size < 1 -> ValueError.
  Подсказка по порядку: кладите в очередь (индекс, элемент), результаты — в
  список по индексу.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Нужны ли частичные результаты? Что
    делать с ошибкой одного элемента — остановка или пропуск?)
  - asyncio.Queue(maxsize) и что значит await queue.put на полной очереди.
  - Как корректно завершить воркеров (sentinel, queue.join, отмена)?
  - Как не оставить «висящие» задачи при исключении (TaskGroup)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t21

Подсказки:
  1. async with asyncio.TaskGroup() as tg: tg.create_task(producer()); воркеры.
  2. После последнего элемента producer кладёт по одному None на воркера.
  3. async for / обычный for — определи тип через hasattr(source, "__aiter__").
"""
import asyncio  # noqa: F401


async def run_pipeline(source, handler, workers=3, queue_size=10):
    raise NotImplementedError
