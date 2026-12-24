"""
РЕШЕНИЕ задачи 12. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: один процесс или кластер (Redis + Lua), потокобезопасность,
политика при превышении (429 + Retry-After).

Разбор.
  - Token bucket допускает всплеск до capacity и средний темп rate. Fixed window
    пропускает двойной всплеск на границе окон, sliding log точен, но хранит все
    метки времени.
  - «Ленивое» пополнение: вместо таймера при каждом обращении считаем, сколько
    токенов накапало за прошедшее время. Ни фоновых потоков, ни утечек.
  - Дробные токены хранятся как float; ошибки округления на длинной дистанции
    малы, но для строгости можно считать в целых «микротокенах».
  - retry_after = (cost - tokens) / rate; недостаточно только знать «нет» —
    клиенту нужен заголовок Retry-After.
  - Рост словаря ключей: удалять корзины, которые давно полные и неактивные
    (TTL), иначе утечка памяти при миллионах клиентов.

Что спрашивают дальше: распределённый лимитер, sliding window counter, как
тестировать время (инъекция clock).
"""
import time


class RateLimiter:
    def __init__(self, rate, capacity, clock=time.monotonic):
        if rate <= 0:
            raise ValueError("rate must be > 0")
        if capacity < 1 or int(capacity) != capacity:
            raise ValueError("capacity must be an integer >= 1")
        self._rate = rate
        self._capacity = capacity
        self._clock = clock
        self._buckets = {}

    def _refill(self, key):
        now = self._clock()
        tokens, last = self._buckets.get(key, (float(self._capacity), now))
        tokens = min(self._capacity, tokens + (now - last) * self._rate)
        self._buckets[key] = (tokens, now)
        return tokens

    def allow(self, key, cost=1):
        tokens = self._refill(key)
        if cost > self._capacity or tokens < cost:
            return False
        self._buckets[key] = (tokens - cost, self._buckets[key][1])
        return True

    def retry_after(self, key, cost=1):
        if cost > self._capacity:
            raise ValueError("cost exceeds capacity")
        tokens = self._refill(key)
        return max(0.0, (cost - tokens) / self._rate)

    def __len__(self):
        return len(self._buckets)
