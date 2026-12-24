# Урок 12. Декораторы и менеджеры контекста

Время: ~45 минут. Примеры: [test_demo.py](test_demo.py) (`-k l12_decorators.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| атрибуты `[Obsolete]` (только метаданные) | декоратор `@name` — **функция, оборачивающая функцию** |
| AOP, middleware, `DelegatingHandler` | декораторы: логирование, кэш, повтор, проверка прав, замер времени |
| `using (var x = ...) { }` | `with ... as x:` |
| `IDisposable.Dispose()` | `__exit__` (или `try/finally`) |
| `lock (obj)` | `with lock:` |
| `try/finally` для очистки | `@contextmanager` + `yield` внутри `try/finally` |
| `Lazy<T>`, мемоизация вручную | `functools.cache` / `lru_cache` |
| `[MethodImpl]`, `[Authorize]` | свои декораторы на функциях и методах |

## Главное

**Декоратор — это функция, принимающая функцию и возвращающая функцию.** Запись `@deco` над `def f` эквивалентна `f = deco(f)`:

```python
import functools

def call_counter(fn):
    @functools.wraps(fn)          # сохраняет __name__, __doc__ исходной функции
    def wrapper(*args, **kwargs):
        wrapper.calls += 1
        return fn(*args, **kwargs)
    wrapper.calls = 0
    return wrapper
```

Всегда принимай `*args, **kwargs`, возвращай результат исходной функции и добавляй `@functools.wraps`: иначе отладка, документация и `help()` показывают `wrapper`.

**Декоратор с параметрами** — это фабрика, возвращающая декоратор (три уровня вложенности): `@retry(times=3)` вызывается как `retry(times=3)(func)`.

**Состояние** хранят в замыкании (`nonlocal`), в атрибуте обёртки (`wrapper.calls`) или в классе с `__call__`.

**Порядок.** Несколько декораторов применяются снизу вверх: `@a @b def f` — это `a(b(f))`.

**Декораторы методов и классов.** Метод получает `self` первым в `*args`; существуют встроенные `@property`, `@staticmethod`, `@classmethod`, `@functools.cached_property`; декораторы классов (`@dataclass`) принимают класс и возвращают его.

**Менеджеры контекста.** Протокол: `__enter__(self)` (значение для `as`) и `__exit__(self, exc_type, exc, tb)`. Если `__exit__` возвращает истину, исключение **подавляется**; ложь/`None` — исключение продолжает подниматься. Короткий способ:

```python
from contextlib import contextmanager

@contextmanager
def opened(log):
    log.append("open")
    try:
        yield log                # здесь выполняется тело with
    finally:
        log.append("close")      # выполняется и при исключении
```

Полезное в `contextlib`: `suppress(KeyError)`, `closing`, `ExitStack` (динамический набор менеджеров), `redirect_stdout`, `nullcontext`. Несколько менеджеров в одной строке: `with a() as x, b() as y:`.

**Файлы.** `with open(path) as f:` закрывает файл даже при ошибке; без `with` закрытие зависит от сборщика мусора.

## Упражнения

В [stub.py](stub.py): декораторы `call_counter`, `memoize`, `retry(...)`, `once`; менеджеры контекста `Transaction` (класс), `captured_log` и `suppress_errors` (через `@contextmanager`). Эталон: `SOLUTION=1 ... -k l12_decorators`.
