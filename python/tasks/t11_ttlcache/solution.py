"""
РЕШЕНИЕ задачи 11. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: потокобезопасность (Lock), защита от stampede, фоновая
очистка.

Разбор.
  - Храним момент истечения (expires_at), а не момент записи: у записей
    разные ttl, и проверка сводится к clock() >= expires_at.
  - time.monotonic не скачет при переводе системных часов, в отличие от
    time.time: для интервалов — только он.
  - Просрочка проверяется «лениво» при чтении; cleanup нужен, чтобы память не
    росла от записей, которые никто не читает.
  - Вытеснение: сначала чистим просроченные, затем при нехватке места убираем
    запись с ближайшим истечением (min по expires_at; для больших кэшей —
    heapq). Перезапись существующего ключа места не требует.
  - get_or_set использует sentinel, иначе 0/None выглядели бы как «нет в кэше».
  - Cache stampede: при просрочке популярного ключа N потоков вызовут factory
    одновременно — решают блокировкой на ключ или singleflight.

Что спрашивают дальше: functools.lru_cache vs свой кэш, Redis TTL,
проактивное обновление (refresh-ahead).
"""
import time

_MISSING = object()


class TTLCache:
    def __init__(self, ttl, clock=time.monotonic, max_size=None):
        if ttl <= 0:
            raise ValueError("ttl must be > 0")
        if max_size is not None and max_size < 1:
            raise ValueError("max_size must be >= 1")
        self._ttl = ttl
        self._clock = clock
        self._max_size = max_size
        self._data = {}

    def _expired(self, expires_at):
        return self._clock() >= expires_at

    def set(self, key, value, ttl=None):
        if key not in self._data and self._max_size is not None and len(self._data) >= self._max_size:
            self.cleanup()
            if len(self._data) >= self._max_size:
                oldest = min(self._data, key=lambda k: self._data[k][1])
                del self._data[oldest]
        self._data[key] = (value, self._clock() + (self._ttl if ttl is None else ttl))

    def get(self, key, default=None):
        entry = self._data.get(key)
        if entry is None:
            return default
        if self._expired(entry[1]):
            del self._data[key]
            return default
        return entry[0]

    def get_or_set(self, key, factory):
        value = self.get(key, _MISSING)
        if value is _MISSING:
            value = factory()
            self.set(key, value)
        return value

    def cleanup(self):
        dead = [k for k, (_, exp) in self._data.items() if self._expired(exp)]
        for key in dead:
            del self._data[key]
        return len(dead)

    def __len__(self):
        return sum(1 for _, exp in self._data.values() if not self._expired(exp))

    def __contains__(self, key):
        entry = self._data.get(key)
        return entry is not None and not self._expired(entry[1])
