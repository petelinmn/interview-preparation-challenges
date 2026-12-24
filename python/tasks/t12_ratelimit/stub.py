"""
Задача 12: ограничитель частоты (token bucket)

Контекст. API нельзя перегружать: каждому клиенту разрешено ограниченное число
запросов в секунду, но короткие всплески допустимы.

Требования (RateLimiter):
  1. RateLimiter(rate, capacity, clock=time.monotonic): rate — токенов в
     секунду (> 0), capacity — размер корзины (>= 1, целое); иначе ValueError.
     Каждый ключ начинает с полной корзиной.
  2. allow(key, cost=1) -> bool: если токенов хватает — списывает cost и
     возвращает True, иначе False и ничего не списывается. cost > capacity
     всегда False. Токены пополняются со временем (rate в секунду), но не
     выше capacity; дробные токены накапливаются.
  3. retry_after(key, cost=1) -> float: через сколько секунд allow пройдёт
     (0.0, если уже можно). cost > capacity -> ValueError.
  4. Ключи независимы друг от друга. len(limiter) — число известных ключей.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Один процесс или много — тогда Redis?
    Нужна ли потокобезопасность? Чем отличаются fixed window, sliding window,
    token bucket, leaky bucket?)
  - Почему корзину не нужно пополнять таймером, а можно считать «лениво»?
  - Как не дать словарю ключей расти бесконечно?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t12

Подсказки:
  1. Храни (tokens, last_time) на ключ.
  2. При обращении: tokens = min(capacity, tokens + (now - last) * rate).
"""
import time  # noqa: F401


class RateLimiter:
    def __init__(self, rate, capacity, clock=time.monotonic):
        raise NotImplementedError

    def allow(self, key, cost=1):
        raise NotImplementedError

    def retry_after(self, key, cost=1):
        raise NotImplementedError

    def __len__(self):
        raise NotImplementedError
