"""
РЕШЕНИЕ задачи 36. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: идемпотентность вызова, какие ошибки временные, лимит
времени целиком, заголовок Retry-After.

Разбор.
  - Экспоненциальная задержка: base * factor^(n-1), ограниченная max_delay,
    чтобы пауза не росла до часов.
  - Джиттер размывает повторы разных клиентов во времени: без него после общего
    сбоя все клиенты вернутся в одну и ту же секунду и снова завалят сервис.
    Формула «±jitter»: множитель 1 - j + 2*j*rand().
  - Внедрение sleep/rand/clock делает логику детерминированной: тесты не ждут
    и проверяют точные задержки.
  - CancelledError — BaseException и сигнал отмены: перехватывать его
    нельзя, иначе отмена задачи (например, по таймауту) превратится в «ещё
    одну попытку». Явная ветка except CancelledError: raise стоит перед
    общей, чтобы работать даже при retry_on=(BaseException,).
  - Дедлайн проверяем ДО паузы: нет смысла ждать, если после ожидания времени
    на следующую попытку уже нет.
  - Повтор небезопасен для неидемпотентных операций; решение — ключи
    идемпотентности.

Что спрашивают дальше: circuit breaker, bulkhead, tenacity/backoff, hedged requests.
"""
import asyncio
import random
import time


def delays(attempts, base_delay, factor, max_delay):
    return [min(max_delay, base_delay * factor ** i) for i in range(max(0, attempts - 1))]


async def retry_async(func, *, attempts=3, base_delay=0.1, factor=2.0, max_delay=5.0, jitter=0.0,
                      retry_on=(Exception,), sleep=asyncio.sleep, rand=random.random, deadline=None,
                      clock=time.monotonic):
    if attempts < 1:
        raise ValueError("attempts must be >= 1")
    pauses = delays(attempts, base_delay, factor, max_delay)
    for attempt in range(attempts):
        try:
            return await func()
        except asyncio.CancelledError:
            raise
        except retry_on:
            if attempt == attempts - 1:
                raise
            delay = pauses[attempt]
            if jitter > 0:
                delay *= 1 - jitter + 2 * jitter * rand()
            if deadline is not None and clock() + delay > deadline:
                raise
            await sleep(delay)
