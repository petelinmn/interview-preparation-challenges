# Учебник Python для .NET-разработчика

18 коротких уроков: прочитал → запустил примеры → решил мини-задания. Цель: за 2–3 дня начать писать на Python опытному программисту. Ты уже знаешь классы, дженерики, LINQ и `async/await`; здесь разбирается только то, **как это делается в Python и что в нём иначе**. Главное отличие: динамическая типизация (типы-подсказки интерпретатор не проверяет), отступы вместо скобок, «всё — объект», а многие вещи, ради которых в .NET подключают пакеты, уже есть в стандартной библиотеке.

Нужен Python 3.11 или новее (проверено на 3.13), только стандартная библиотека и `unittest`. Все команды выполняются из папки `python/`.

## Установка

```bash
# Windows: https://www.python.org/downloads/  (отметь "Add python.exe to PATH" или используй лаунчер py)
py -3.13 --version        # Windows
python3 --version         # Linux/macOS
```

В Windows запускай как `py -3.13` (команда `python` в Git Bash может оказаться заглушкой Microsoft Store). Для VS Code поставь расширение **Python** (Pylance): подсказки, переход к определению, запуск тестов. Интерактивный REPL: `py -3.13` без аргументов — удобно проверять мелочи.

## Как проходить урок

Каждый урок — папка `tutorial/lNN_тема/`:

| Файл | Зачем |
|---|---|
| `LESSON.md` | теория: таблица «C# → Python», главное, ловушки |
| `test_demo.py` | примеры с `assert`: читай, меняй, запускай |
| `stub.py` | **твои задания**: условие в докстрингах, внутри `raise NotImplementedError` |
| `solution.py` | эталон с разбором (подглядывай после попытки) |
| `test_<тема>.py` | тесты упражнений |

1. Прочитай `LESSON.md`.
2. Запусти примеры: `py -3.13 -m unittest discover -t . -s tutorial -k l05_comprehensions.test_demo -v`. Они всегда проходят; меняй их и смотри, что сломается.
3. Открой `stub.py`, замени `raise NotImplementedError` на код, запусти `py -3.13 -m unittest discover -t . -s tutorial -k l05_comprehensions`. Пока не решено, тесты падают с `NotImplementedError`.
4. Застрял: подсказки в докстрингах заготовки, затем `solution.py`. Проверить эталон: `SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l05_comprehensions` (PowerShell: `$env:SOLUTION=1`, не забудь потом `Remove-Item Env:SOLUTION`).
5. Прочитай `test_<тема>.py`: там показан типичный стиль тестов на `unittest`.

Править нужно только `stub.py`. Все уроки сразу: `py -3.13 -m unittest discover -t . -s tutorial`.

## План на три дня

| Блок | Уроки | Примерно |
|---|---|---|
| **День 1. Основа языка** | | |
| утро | [1 основы](l01_basics/LESSON.md), [2 строки](l02_strings/LESSON.md), [3 последовательности](l03_sequences/LESSON.md) | 3 ч |
| день | [4 словари и множества](l04_dicts/LESSON.md), [5 включения](l05_comprehensions/LESSON.md), [6 функции](l06_functions/LESSON.md) | 3 ч |
| **День 2. Абстракции** | | |
| утро | [7 классы](l07_classes/LESSON.md), [8 dataclass и enum](l08_dataclasses/LESSON.md), [9 наследование](l09_inheritance/LESSON.md) | 3 ч |
| день | [10 исключения](l10_exceptions/LESSON.md), [11 генераторы](l11_generators/LESSON.md), [12 декораторы и `with`](l12_decorators/LESSON.md) | 3 ч |
| **День 3. Практика** | | |
| утро | [13 файлы и JSON](l13_files/LESSON.md), [14 стандартная библиотека](l14_stdlib/LESSON.md), [15 дата и регулярки](l15_datetime_regex/LESSON.md) | 3 ч |
| день | [16 потоки и asyncio](l16_concurrency/LESSON.md), [17 тестирование](l17_testing/LESSON.md), [18 проект](l18_capstone/LESSON.md) | 3 ч |

Если времени мало, обязательный минимум: 1–12, 16. Остальное догонишь по ходу работы.

## Уроки

| # | Урок | Темы | Упражнения |
|---|---|---|---|
| 1 | [Основы](l01_basics/LESSON.md) | переменные, типы, `if`/`for`/`while`, `//` и `%` | `min_max`, `fizzbuzz`, `div_mod`, `collatz_steps` |
| 2 | [Строки](l02_strings/LESSON.md) | `str`, срезы, f-строки, методы | `reverse`, `initials`, `caesar`, `parse_kv`, `wrap` |
| 3 | [Последовательности](l03_sequences/LESSON.md) | `list`, `tuple`, срезы, `sorted`, `bisect` | `chunk`, `rotate`, `insert_sorted`, `moving_sums` |
| 4 | [Словари и множества](l04_dicts/LESSON.md) | `dict`, `set`, `Counter`, `defaultdict` | `word_count`, `invert_multi`, `merge_sum`, `deep_get` |
| 5 | [Включения](l05_comprehensions/LESSON.md) | list/dict/set comprehension, выражения-генераторы | `transpose`, `primes_up_to`, `run_length` |
| 6 | [Функции](l06_functions/LESSON.md) | `*args`/`**kwargs`, замыкания, значения по умолчанию | `make_counter`, `compose`, `build_url`, `append_to` |
| 7 | [Классы](l07_classes/LESSON.md) | `__init__`, `@property`, dunder-методы | `Rect`, `Ticker`, `Account`, `Vec2`, `Temperature` |
| 8 | [dataclass и enum](l08_dataclasses/LESSON.md) | `@dataclass`, `frozen`, `Enum`, `IntEnum` | `Money`, `Task`, `Color`, `Priority`, `Version` |
| 9 | [Наследование](l09_inheritance/LESSON.md) | `super()`, `ABC`, миксины, MRO, duck typing | `Shape`, `Animal`, `JsonMixin`, `CaseInsensitiveDict` |
| 10 | [Исключения](l10_exceptions/LESSON.md) | `try/except/else/finally`, `raise from`, свои типы | `parse_age`, `safe_int`, `retry`, `with_cleanup` |
| 11 | [Генераторы](l11_generators/LESSON.md) | `yield`, ленивость, `itertools`, `__iter__` | `fib`, `chunked`, `windowed`, `flatten`, `Countdown` |
| 12 | [Декораторы и `with`](l12_decorators/LESSON.md) | `functools.wraps`, декоратор с аргументами, `@contextmanager` | `memoize`, `retry`, `once`, `Transaction` |
| 13 | [Файлы и JSON](l13_files/LESSON.md) | `pathlib`, `open`, `json`, `csv`, атомарная запись | `write_csv`, `save_json`, `find_files`, `parse_env_file` |
| 14 | [Стандартная библиотека](l14_stdlib/LESSON.md) | `collections`, `heapq`, `functools`, `statistics` | `top_n_words`, `sliding_max`, `LRUCache` |
| 15 | [Дата и регулярки](l15_datetime_regex/LESSON.md) | `datetime`/`timedelta`, `re` | `age_on`, `add_workdays`, `extract_emails`, `parse_log_line` |
| 16 | [Потоки и asyncio](l16_concurrency/LESSON.md) | GIL, `ThreadPoolExecutor`, `Lock`, `gather`, `TaskGroup` | `parallel_map`, `gather_limited`, `first_success`, `worker_pool` |
| 17 | [Тестирование](l17_testing/LESSON.md) | `unittest`, `mock`, `patch`, `argparse`, `venv`/`pip` | `ReportService`, `load_port`, `parse_cli` |
| 18 | [Мини-проект: склад](l18_capstone/LESSON.md) | всё вместе: `Decimal`, команды, ошибки | `Inventory`, `run_script` |

## Шпаргалка C# → Python

| C# | Python |
|---|---|
| `var x = 5;` | `x = 5` (тип у значения, не у переменной) |
| `List<T>`, `Dictionary<K,V>`, `HashSet<T>` | `list`, `dict`, `set` |
| `null` | `None` (сравнивай через `is None`) |
| `foreach (var x in xs)` | `for x in xs:` |
| `for (int i = 0; ...)` | `for i in range(n):`, `enumerate(xs)` |
| LINQ `Select/Where/ToList` | `[f(x) for x in xs if p(x)]`, `map`/`filter` |
| `string.Join(",", xs)` | `",".join(xs)` |
| `$"{x}"` | `f"{x}"` |
| `a ? b : c` | `b if a else c` |
| `x is Foo f` | `isinstance(x, Foo)`, `match` (3.10+) |
| `interface` | `Protocol`, `ABC`, или просто duck typing |
| `class Foo : Bar` | `class Foo(Bar):` (допускается несколько баз) |
| `record` | `@dataclass(frozen=True)` |
| `enum` | `enum.Enum` |
| `readonly`, `private` | соглашение: `_name` (внутреннее), `__name` (искажение имён) |
| `property { get; set; }` | `@property` + `@x.setter` |
| `ToString()`, `Equals`, `GetHashCode`, `IComparable` | `__str__`/`__repr__`, `__eq__`, `__hash__`, `__lt__` |
| `try/catch/finally` | `try/except/else/finally` |
| `using` | `with` |
| `yield return` | `yield` |
| `IEnumerable<T>` | любой итерируемый объект (`__iter__`) |
| `Task`, `async/await` | `asyncio`: `async def`, `await`, `gather` |
| `lock` | `threading.Lock` |
| `[Fact]`, Moq | `unittest.TestCase`, `unittest.mock` |
| NuGet, `.csproj` | `pip`, `pyproject.toml`, `venv` |
| `Main` | `if __name__ == "__main__":` |

## Десять ловушек (каждая разобрана в уроках)

1. **Изменяемое значение по умолчанию**: `def f(x=[])` — один список на все вызовы; используй `None` (урок 6).
2. **`is` не равно `==`**: `is` сравнивает идентичность; для `None` — `is None`, для значений — `==` (урок 1).
3. **Поздняя привязка в замыканиях**: лямбды в цикле видят последнее значение переменной (урок 6).
4. **`//` и `%` округляют к минус бесконечности**, а не к нулю, как в C# (урок 1).
5. **Присваивание не копирует**: `b = a` для `list`/`dict` — вторая ссылка на тот же объект; `[[0]*3]*3` даёт три одинаковые строки (урок 3).
6. **Изменение коллекции во время обхода** ломает цикл или бросает `RuntimeError` (урок 4).
7. **Генератор одноразовый**: второй обход пуст (урок 11).
8. **`bool` — это `int`**: `True + True == 2`, `isinstance(True, int)` (урок 1).
9. **Числа с плавающей точкой и деньги**: `0.1 + 0.2 != 0.3`, для денег `Decimal` (урок 18).
10. **Потоки не ускоряют вычисления (GIL)**, а блокирующий вызов внутри `async` замораживает весь цикл событий (урок 16).

## Что осталось за рамками

Аннотации типов и `mypy`/`pyright` (кратко в уроке 17), `pytest`, `pydantic`, веб-фреймворки (FastAPI, Django), `requests`/`httpx`, `numpy`/`pandas`, `multiprocessing` в деталях, метаклассы, дескрипторы, `ctypes`. Всё это ставится через `pip` и опирается на фундамент учебника.

## Что дальше

После учебника переходи к [задачам для live coding](../README.md): 40 задач, отсортированных по сложности в таблице.
