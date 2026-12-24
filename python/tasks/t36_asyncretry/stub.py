"""
Задача 36: асинхронные повторы с экспоненциальной задержкой

Контекст. Вызовы внешних сервисов иногда падают. Нужен async-аналог retry:
задержки растут, есть джиттер, общий дедлайн и отмена.

Требования:
  async def retry_async(func, *, attempts=3, base_delay=0.1, factor=2.0,
                        max_delay=5.0, jitter=0.0, retry_on=(Exception,),
                        sleep=asyncio.sleep, rand=random.random, deadline=None,
                        clock=time.monotonic)
    func — async функция без аргументов. Возвращает её результат.
  1. Не более attempts вызовов (attempts >= 1, иначе ValueError).
  2. Между попытками await sleep(delay), где delay = min(max_delay,
     base_delay * factor**(номер_неудачной_попытки-1)), затем (если jitter > 0)
     умножается на (1 - jitter + 2*jitter*rand()) — разброс ±jitter. Пример:
     base 0.1, factor 2: 0.1, 0.2, 0.4, ... Перед первой попыткой и после
     последней — НЕ спим.
  3. Исключения вне retry_on пробрасываются сразу. После последней неудачной
     попытки пробрасывается ПОСЛЕДНЕЕ исключение (с цепочкой __cause__ от
     предыдущей не требуется).
  4. deadline — абсолютный момент по clock(): если следующая пауза не уложится
     (clock() + delay > deadline) — не ждём, а сразу пробрасываем последнее
     исключение (TimeoutError НЕ придумывай).
  5. asyncio.CancelledError НИКОГДА не перехватывается и не повторяется
     (это BaseException — убедись, что retry_on=(BaseException,) не ломает отмену:
     отменённую задачу не повторяем, даже если указано BaseException).
  6. Возвращает результат первой успешной попытки.
  Дополнительно: delays(attempts, base_delay, factor, max_delay) -> list[float]:
  чистая функция, возвращает список пауз между попытками (длина attempts-1).

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Идемпотентность вызова! Повтор POST
    может задвоить платёж. Circuit breaker? Retry-After сервера?)
  - Зачем джиттер (синхронизированные повторы клиентов — «thundering herd»)?
  - Почему нельзя глотать CancelledError?
  - Как тестировать время без реальных пауз (внедрение sleep, rand, clock)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t36

Подсказки:
  1. for attempt in range(1, attempts + 1): try/except retry_on.
  2. except asyncio.CancelledError: raise — ставь ПЕРЕД общим except.
"""
import asyncio  # noqa: F401
import random  # noqa: F401
import time  # noqa: F401


def delays(attempts, base_delay, factor, max_delay):
    raise NotImplementedError


async def retry_async(func, *, attempts=3, base_delay=0.1, factor=2.0, max_delay=5.0, jitter=0.0,
                      retry_on=(Exception,), sleep=asyncio.sleep, rand=random.random, deadline=None,
                      clock=time.monotonic):
    raise NotImplementedError
