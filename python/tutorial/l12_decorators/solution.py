"""Решение урока 12.

Разбор:
  * call_counter: счётчик — атрибут функции-обёртки, инкремент ДО вызова fn, поэтому
    падающие вызовы тоже считаются. wraps копирует __name__/__doc__ (и __wrapped__).
  * memoize: ключ строим из args и отсортированных kwargs; dict.get с сентинелем отличает
    «нет в кэше» от «закэшировано None».
  * retry: три уровня: retry(...) -> decorator(fn) -> wrapper(...). Последнюю ошибку
    пробрасываем через `raise last`.
  * once: хранит сентинел «ещё не вызывали».
  * Transaction: снимок через dict(store); откат — `store.clear(); store.update(snapshot)`,
    чтобы остался тот же объект. __exit__ возвращает False: исключение идёт дальше.
  * captured_log / suppress_errors: @contextmanager превращает генератор в менеджер;
    try/finally в captured_log гарантирует запись «exit» даже при ошибке; suppress_errors
    ловит только нужные типы (`except types`), остальные поднимаются сами.
"""
import functools
from contextlib import contextmanager

_MISSING = object()


def call_counter(fn):
    @functools.wraps(fn)
    def wrapper(*args, **kwargs):
        wrapper.calls += 1
        return fn(*args, **kwargs)

    wrapper.calls = 0
    return wrapper


def memoize(fn):
    cache = {}

    @functools.wraps(fn)
    def wrapper(*args, **kwargs):
        key = (args, tuple(sorted(kwargs.items())))
        result = cache.get(key, _MISSING)
        if result is _MISSING:
            result = cache[key] = fn(*args, **kwargs)
        return result

    wrapper.cache = cache
    wrapper.cache_clear = cache.clear
    return wrapper


def retry(attempts=3, exceptions=(Exception,)):
    if attempts < 1:
        raise ValueError("attempts must be >= 1")

    def decorator(fn):
        @functools.wraps(fn)
        def wrapper(*args, **kwargs):
            last = None
            for _ in range(attempts):
                try:
                    return fn(*args, **kwargs)
                except exceptions as e:
                    last = e
            raise last

        return wrapper

    return decorator


def once(fn):
    result = _MISSING

    @functools.wraps(fn)
    def wrapper(*args, **kwargs):
        nonlocal result
        if result is _MISSING:
            result = fn(*args, **kwargs)
        return result

    return wrapper


class Transaction:
    def __init__(self, store):
        self.store = store
        self._snapshot = None

    def __enter__(self):
        self._snapshot = dict(self.store)
        return self.store

    def __exit__(self, exc_type, exc, tb):
        if exc_type is not None:
            self.store.clear()
            self.store.update(self._snapshot)
        return False


@contextmanager
def captured_log(log, name):
    log.append(f"enter {name}")
    try:
        yield log
    finally:
        log.append(f"exit {name}")


@contextmanager
def suppress_errors(*types):
    try:
        yield
    except types:
        pass
