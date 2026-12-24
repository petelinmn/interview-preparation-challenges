"""
Задача 4: менеджеры контекста

Контекст. Нужно гарантированно освобождать ресурсы и откатывать изменения,
даже если внутри блока with произошло исключение.

Требования:
  1. Класс Transaction(store: dict) — менеджер контекста (методы __enter__ и
     __exit__). Внутри блока изменения идут в `tx.data` — копию store. При
     нормальном выходе копия записывается в store (store.clear(); store.update).
     При исключении store остаётся нетронутым, исключение НЕ подавляется.
     __enter__ возвращает сам объект транзакции. Повторный вход в уже
     использованную транзакцию -> RuntimeError.
  2. Функция-менеджер timer(clock) на contextlib.contextmanager: clock —
     вызываемый объект без аргументов, возвращающий текущее время. Отдаёт
     объект с атрибутом elapsed, который заполняется при выходе из блока (и при
     исключении тоже — через finally).
  3. suppress_and_collect(errors: list, *exc_types) — менеджер контекста
     (contextlib.contextmanager): исключения указанных типов подавляются и
     добавляются в errors; остальные пробрасываются. Если типы не указаны,
     подавляется Exception.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Вложенные транзакции? Потокобезопасность?
    async with?)
  - Что возвращает __exit__ и как это влияет на исключение? Что значат три
    аргумента (тип, значение, traceback)?
  - Когда contextlib.contextmanager удобнее класса, а когда нет?
  - Почему try/finally внутри генератора обязателен?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t04

Подсказки, если застрянешь (читай по одной):
  1. __exit__ возвращает falsy значение, если исключение нужно пробросить.
  2. copy.deepcopy(store) — копия данных транзакции.
  3. В contextmanager: yield внутри try, finally выполняется при исключении.
"""
import contextlib  # noqa: F401
import copy  # noqa: F401


class Transaction:
    def __init__(self, store):
        raise NotImplementedError

    def __enter__(self):
        raise NotImplementedError

    def __exit__(self, exc_type, exc, tb):
        raise NotImplementedError


class _Timing:
    elapsed = None


def timer(clock):
    raise NotImplementedError


def suppress_and_collect(errors, *exc_types):
    raise NotImplementedError
