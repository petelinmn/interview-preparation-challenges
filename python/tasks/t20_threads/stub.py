"""
Задача 20: потоки, очередь и пул воркеров

Контекст. Нужно обрабатывать задачи параллельно в нескольких потоках, получать
результаты и корректно останавливаться. (Для CPU-задач из-за GIL потоки не
ускоряют — для I/O ускоряют; обсуди это.)

Требования (WorkerPool):
  1. WorkerPool(workers, handler): handler(item) -> result. workers >= 1,
     иначе ValueError. Потоки стартуют в конструкторе (daemon=False).
  2. submit(item) -> Future-подобный объект (используй concurrent.futures.Future):
     результат или исключение handler попадают в future. После close()
     submit -> RuntimeError.
  3. Задачи берутся из queue.Queue; одновременно выполняется не более
     `workers` задач.
  4. Исключение handler НЕ убивает поток-воркера: он продолжает работу.
  5. close(wait=True): новые задачи не принимаются, уже принятые ДОДЕЛЫВАЮТСЯ,
     затем потоки останавливаются (сигнал — «ядовитая таблетка»: по одному
     None на воркера). close() идемпотентен. Менеджер контекста: with WorkerPool(...)
     вызывает close() на выходе.
  6. map(items) -> list: отправляет все, возвращает результаты В ПОРЯДКЕ items;
     исключение любого элемента пробрасывается при получении результата.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Ограниченная очередь и backpressure?
    Отмена задач? Почему не взять ThreadPoolExecutor — задача про механику.)
  - Как корректно остановить потоки? Что если handler зависнет?
  - Что такое GIL и когда threading не поможет (multiprocessing)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t20

Подсказки:
  1. Очередь хранит (item, future) или None для остановки.
  2. future.set_result / future.set_exception внутри воркера.
  3. Lock для флага closed, чтобы submit и close не гонялись.
"""
import queue  # noqa: F401
import threading  # noqa: F401
from concurrent.futures import Future  # noqa: F401


class WorkerPool:
    def __init__(self, workers, handler):
        raise NotImplementedError

    def submit(self, item):
        raise NotImplementedError

    def map(self, items):
        raise NotImplementedError

    def close(self, wait=True):
        raise NotImplementedError

    def __enter__(self):
        raise NotImplementedError

    def __exit__(self, *exc):
        raise NotImplementedError
