"""
РЕШЕНИЕ задачи 20. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: ограниченная очередь (backpressure), отмена, таймауты,
CPU или I/O нагрузка.

Разбор.
  - queue.Queue потокобезопасна: put/get синхронизированы внутри, ручной Lock
    для очереди не нужен. Lock нужен лишь для флага closed: иначе submit,
    проверив флаг, мог бы положить задачу ПОСЛЕ ядовитых таблеток, и она
    никогда не выполнится.
  - Future из concurrent.futures — готовый «обещанный результат»:
    set_result/set_exception в воркере, result() у вызывающего (бросает
    исключение handler-а).
  - Воркер ловит Exception и кладёт его в future — иначе исключение убило бы
    поток и пул «тихо» деградировал бы.
  - Остановка «ядовитой таблеткой»: по одному None на воркера; так как очередь
    FIFO, все ранее принятые задачи выполнятся раньше сигнала остановки.
  - GIL: потоки в CPython не исполняют Python-байткод параллельно, поэтому для
    CPU-нагрузки берут multiprocessing/ProcessPoolExecutor, для I/O — потоки
    или asyncio.
  - Не-daemon потоки удерживают процесс; поэтому close() и менеджер контекста
    обязательны.

Что спрашивают дальше: deadlock, Condition/Semaphore/Event, потоки против
процессов против asyncio, reentrant lock.
"""
import queue
import threading
from concurrent.futures import Future


class WorkerPool:
    def __init__(self, workers, handler):
        if workers < 1:
            raise ValueError("workers must be >= 1")
        self._handler = handler
        self._queue = queue.Queue()
        self._lock = threading.Lock()
        self._closed = False
        self._threads = [threading.Thread(target=self._run, daemon=False) for _ in range(workers)]
        for thread in self._threads:
            thread.start()

    def _run(self):
        while True:
            job = self._queue.get()
            if job is None:
                return
            item, future = job
            try:
                future.set_result(self._handler(item))
            except Exception as error:
                future.set_exception(error)

    def submit(self, item):
        future = Future()
        with self._lock:
            if self._closed:
                raise RuntimeError("pool is closed")
            self._queue.put((item, future))
        return future

    def map(self, items):
        futures = [self.submit(item) for item in items]
        return [future.result() for future in futures]

    def close(self, wait=True):
        with self._lock:
            if self._closed:
                return
            self._closed = True
            for _ in self._threads:
                self._queue.put(None)
        if wait:
            for thread in self._threads:
                thread.join()

    def __enter__(self):
        return self

    def __exit__(self, *exc):
        self.close()
        return False
