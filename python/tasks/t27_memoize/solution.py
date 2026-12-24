"""
РЕШЕНИЕ задачи 27. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: методы классов, TTL, async, ключи с неупорядочиваемыми
значениями.

Разбор.
  - OrderedDict с move_to_end(key) при попадании и popitem(last=False) при
    вытеснении — готовый LRU за O(1).
  - Ключ — кортеж (args, отсортированные пары kwargs): хэшируем и независим от
    порядка именованных аргументов. Нехэшируемый аргумент сам даст TypeError
    при попытке положить ключ в словарь — как в functools.lru_cache.
  - Lock защищает только структуру данных. Во время вызова самой функции
    блокировку НЕ держим: иначе рекурсивная fib(n) зависла бы на повторном
    захвате (Lock не реентерабелен), а долгие вызовы сериализовали бы потоки.
    Цена — возможный повторный расчёт одного ключа в двух потоках.
  - Исключение пролетает мимо записи в кэш, потому что запись идёт после
    успешного вызова.
  - Sentinel нужен, чтобы отличить «нет в кэше» от «в кэше лежит None».
  - Поддержка @memoize без скобок: если первый аргумент — вызываемый объект,
    это сама функция.

Что спрашивают дальше: functools.cache, cached_property, TTL-кэш, кэш для async,
singleflight (одновременный расчёт одного ключа один раз).
"""
import functools
import threading
from collections import OrderedDict, namedtuple

CacheInfo = namedtuple("CacheInfo", "hits misses maxsize currsize")
_MISSING = object()


def memoize(maxsize=128):
    if callable(maxsize):
        return memoize()(maxsize)

    def decorator(func):
        cache = OrderedDict()
        lock = threading.Lock()
        stats = {"hits": 0, "misses": 0}

        @functools.wraps(func)
        def wrapper(*args, **kwargs):
            key = (args, tuple(sorted(kwargs.items())))
            hash(key)
            with lock:
                value = cache.get(key, _MISSING)
                if value is not _MISSING:
                    cache.move_to_end(key)
                    stats["hits"] += 1
                    return value
                stats["misses"] += 1
            result = func(*args, **kwargs)
            if maxsize == 0:
                return result
            with lock:
                cache[key] = result
                cache.move_to_end(key)
                if maxsize is not None:
                    while len(cache) > maxsize:
                        cache.popitem(last=False)
            return result

        def cache_info():
            with lock:
                return CacheInfo(stats["hits"], stats["misses"], maxsize, len(cache))

        def cache_clear():
            with lock:
                cache.clear()
                stats["hits"] = stats["misses"] = 0

        wrapper.cache_info = cache_info
        wrapper.cache_clear = cache_clear
        return wrapper

    return decorator
