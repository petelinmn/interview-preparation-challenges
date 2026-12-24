"""Урок 16. Потоки и asyncio.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l16_concurrency
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l16_concurrency
"""


def parallel_map(fn, items, workers=4):
    """Применить fn к каждому элементу в пуле из `workers` потоков; результаты в порядке items.

    Первая (по порядку элементов) ошибка fn пробрасывается как есть. workers < 1 -> ValueError.
    Подсказка: ThreadPoolExecutor.map.
    """
    raise NotImplementedError


class SafeCounter:
    """Потокобезопасный счётчик (начальное значение 0).

    increment(n=1) -> новое значение; свойство value. При тысячах одновременных increment
    из нескольких потоков итог точный. Подсказка: threading.Lock.
    """

    def __init__(self):
        raise NotImplementedError

    def increment(self, n=1):
        raise NotImplementedError

    @property
    def value(self):
        raise NotImplementedError


def threaded_pipeline(items, fn, workers=3):
    """Обработать items пулом из ровно `workers` потоков (не больше, чем элементов) через
    queue.Queue — БЕЗ ThreadPoolExecutor. Вернуть список результатов в порядке items.

    Если fn падает на некоторых элементах, остальные всё равно обрабатываются, а после завершения
    всех потоков пробрасывается ошибка элемента с НАИМЕНЬШИМ индексом. workers < 1 -> ValueError.
    """
    raise NotImplementedError


async def gather_limited(factories, limit):
    """Выполнить корутины одновременно, но не более `limit` за раз; результаты в порядке factories.

    factories — список функций без аргументов, каждая возвращает корутину (корутину нельзя
    создавать заранее: она «оживёт» вне семафора). limit < 1 -> ValueError. Ошибка корутины
    пробрасывается. Подсказка: asyncio.Semaphore + gather.
    """
    raise NotImplementedError


async def first_success(factories):
    """Запустить все корутины одновременно и вернуть результат ПЕРВОЙ успешно завершившейся;
    остальные отменить (и дождаться их отмены). Упавшие пропускаются.

    Если упали все — ExceptionGroup("all failed", [ошибки]). Пустой список -> ValueError.
    Подсказка: asyncio.create_task / ensure_future + asyncio.as_completed.
    """
    raise NotImplementedError


async def with_timeout(factory, seconds, default=None):
    """Результат корутины factory() либо default, если за `seconds` она не завершилась
    (при таймауте корутина отменяется). Ошибки самой корутины пробрасываются.
    """
    raise NotImplementedError


async def worker_pool(items, fn, workers=3):
    """Обработать items асинхронной функцией fn (async def fn(item)) с помощью `workers`
    корутин-рабочих, берущих задания из asyncio.Queue; результаты в порядке items.

    Одновременно выполняется не более `workers` вызовов fn. Пустой items -> []. workers < 1 -> ValueError.
    """
    raise NotImplementedError


async def countdown_async(n):
    """Асинхронный генератор: n, n-1, ..., 1 (между элементами — `await asyncio.sleep(0)`).
    n <= 0 -> ничего не отдаёт. Это именно async-генератор (async def с yield).
    """
    raise NotImplementedError


async def collect(aiterable):
    """Собрать элементы асинхронного итерируемого в список (async for / асинхронное включение)."""
    raise NotImplementedError
