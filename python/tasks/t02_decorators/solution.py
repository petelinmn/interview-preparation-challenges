"""
РЕШЕНИЕ задачи 2. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру:
  - Нужна ли экспоненциальная задержка с джиттером? Для API — да; здесь
    постоянная.
  - Что считать временной ошибкой: сетевые таймауты — да, ValueError — нет.

Разбор.
  - Декоратор с аргументами — это функция, возвращающая декоратор: три
    уровня (retry -> decorator -> wrapper). Валидацию times делаем на внешнем
    уровне, чтобы ошибка проявилась при декорировании, а не при первом вызове.
  - functools.wraps копирует __name__, __doc__, __module__ и кладёт оригинал
    в __wrapped__ — иначе отладка и интроспекция видят «wrapper».
  - Пробрасываем именно последнее исключение: на последней попытке просто не
    перехватываем его (раз в except нельзя «забыть» ошибку).
  - sleep как параметр — внедрение зависимости: тесты передают фейк и не
    ждут по-настоящему.
  - count_calls увеличивает счётчик ДО вызова, чтобы упавшие вызовы тоже
    считались. Счётчик не потокобезопасен (+= не атомарен); для потоков нужен Lock.

Что обычно спрашивают дальше:
  - Как сделать то же для async def (await asyncio.sleep, проверка
    inspect.iscoroutinefunction)?
  - Как сделать декоратор работающим и как @retry, и как @retry(times=3)?
"""
import functools
import time


def retry(times, exceptions=(Exception,), delay=0.0, sleep=time.sleep):
    if times < 1:
        raise ValueError("times must be >= 1")

    def decorator(func):
        @functools.wraps(func)
        def wrapper(*args, **kwargs):
            for attempt in range(times):
                try:
                    return func(*args, **kwargs)
                except exceptions:
                    if attempt == times - 1:
                        raise
                    sleep(delay)

        return wrapper

    return decorator


def count_calls(func):
    @functools.wraps(func)
    def wrapper(*args, **kwargs):
        wrapper.calls += 1
        return func(*args, **kwargs)

    wrapper.calls = 0
    return wrapper
