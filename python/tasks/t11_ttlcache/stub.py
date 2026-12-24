"""
Задача 11: кэш с временем жизни (TTL)

Контекст. Результаты запросов кэшируются на ограниченное время. Часы внедряются
через параметр, чтобы тесты не ждали по-настоящему.

Требования (TTLCache):
  1. TTLCache(ttl, clock=time.monotonic, max_size=None). ttl > 0 секунд, иначе
     ValueError. max_size, если задан, >= 1 (иначе ValueError).
  2. set(key, value, ttl=None) — ttl записи переопределяет общий.
  3. get(key, default=None) — значение или default, если ключа нет или запись
     просрочена (запись удаляется). Запись просрочена, когда
     clock() >= момент_записи + ttl.
  4. При превышении max_size вытесняется запись, истекающая раньше всех
     (сначала удаляются все просроченные); перезапись ключа не вытесняет другие.
  5. get_or_set(key, factory) — значение из кэша или factory() (кладёт и
     возвращает). Исключение из factory ничего не кэширует; значения вроде 0 и
     None кэшируются как обычные.
  6. __len__ и __contains__ учитывают только непросроченные записи.
  7. cleanup() -> int удаляет просроченные записи, возвращает их число.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Потокобезопасность? Фоновая очистка или
    «ленивая»? Как защититься от cache stampede?)
  - Почему time.monotonic, а не time.time?
  - Как сделать вытеснение эффективно (heap по сроку жизни)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t11

Подсказки:
  1. Храни (value, expires_at).
  2. Для различения «нет ключа» и None используй sentinel = object().
"""
import time  # noqa: F401


class TTLCache:
    def __init__(self, ttl, clock=time.monotonic, max_size=None):
        raise NotImplementedError

    def set(self, key, value, ttl=None):
        raise NotImplementedError

    def get(self, key, default=None):
        raise NotImplementedError

    def get_or_set(self, key, factory):
        raise NotImplementedError

    def cleanup(self):
        raise NotImplementedError

    def __len__(self):
        raise NotImplementedError

    def __contains__(self, key):
        raise NotImplementedError
