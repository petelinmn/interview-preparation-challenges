# Python: задачи для live coding

Python 3.11+ (проверено на 3.13), только стандартная библиотека, тесты на `unittest`. Команды запускай из этой папки (в Windows запускай как `py -3.13`, в Linux/macOS как `python3`).

## Как работать

1. Открой `tasks/tNN_name/stub.py`: условие, вопросы интервьюеру и заготовка.
2. Реши и запусти тесты задачи: `py -3.13 -m unittest discover -t . -s tasks -k tNN`.
3. Сверься с `solution.py` (разбор в докстринге). Прогнать тесты против эталона: переменная окружения `SOLUTION=1`
   (PowerShell: `$env:SOLUTION=1`, bash: `SOLUTION=1 py -3.13 -m ...`).

Все тесты сразу: `py -3.13 -m unittest discover -t . -s tasks`.

Впервые на Python? Начни с [учебника для .NET-разработчика](tutorial/README.md): 18 уроков с мини-упражнениями.

## Задачи

| № | Задача | Сложность | Что тренирует |
|---|---|---|---|
| 1 | [Анаграммы и частоты слов](tasks/t01_groupby/stub.py) | лёгкая | `dict`, `defaultdict`, `Counter`, регулярные выражения |
| 2 | [Декораторы retry и count_calls](tasks/t02_decorators/stub.py) | лёгкая | замыкания, `functools.wraps`, декоратор с аргументами |
| 3 | [Генераторы](tasks/t03_generators/stub.py) | лёгкая | `yield`, ленивость, `deque`, ранняя валидация |
| 7 | [Вложенные структуры](tasks/t07_flatten/stub.py) | лёгкая | рекурсия и стек, `flatten`, словари |
| 8 | [Разбор логов](tasks/t08_logparse/stub.py) | лёгкая | `re`, `dataclass(frozen)`, `Counter`, даты |
| 9 | [CSV и отчёты](tasks/t09_csvreport/stub.py) | лёгкая | `csv`, `Decimal`, агрегация, устойчивый разбор |
| 13 | [Интервалы](tasks/t13_intervals/stub.py) | лёгкая | сортировка, слияние, sweep line |
| 17 | [Свой тип-последовательность](tasks/t17_protocols/stub.py) | лёгкая | dunder-методы, срезы, `NotImplemented` |
| 24 | [Длительности](tasks/t24_duration/stub.py) | лёгкая | `re`, `divmod`, форматирование |
| 25 | [Пагинация](tasks/t25_paginate/stub.py) | лёгкая | offset и курсор, непрозрачный курсор, ленивая выгрузка |
| 26 | [Слияние и сравнение словарей](tasks/t26_dictdiff/stub.py) | лёгкая | глубокая копия, diff по путям, round trip |
| 28 | [Числа прописью и римские цифры](tasks/t28_words/stub.py) | лёгкая | жадные таблицы, каноничность, ловушка `bool` |
| 29 | [Кошелёк](tasks/t29_wallet/stub.py) | лёгкая | иерархия исключений, `Decimal`, атомарность |
| 4 | [Менеджеры контекста](tasks/t04_context/stub.py) | средняя | `__enter__`/`__exit__`, `contextlib`, откат |
| 5 | [Склад на dataclass](tasks/t05_dataclasses/stub.py) | средняя | `dataclass`, `default_factory`, `__post_init__`, валидация |
| 6 | [asyncio: лимит и таймауты](tasks/t06_asyncio/stub.py) | средняя | `Semaphore`, `TaskGroup`, отмена задач, таймауты |
| 10 | [Валидатор по схеме](tasks/t10_validate/stub.py) | средняя | рекурсия, `bool` против `int`, сбор всех ошибок |
| 11 | [TTL-кэш](tasks/t11_ttlcache/stub.py) | средняя | внедрение часов, вытеснение, sentinel |
| 12 | [Token bucket](tasks/t12_ratelimit/stub.py) | средняя | ограничение частоты, ленивое пополнение, `Retry-After` |
| 14 | [Шина событий](tasks/t14_events/stub.py) | средняя | observer, замыкания-отписки, изоляция ошибок |
| 15 | [Топологическая сортировка](tasks/t15_toposort/stub.py) | средняя | граф, алгоритм Кана, поиск цикла, `heapq` |
| 16 | [Версии (semver)](semver)](tasks/t16_semver/stub.py) | средняя | `total_ordering`, `__hash__`, регулярные выражения |
| 18 | [Дескрипторы и свойства](tasks/t18_descriptors/stub.py) | средняя | `__set_name__`, data-дескрипторы, `property` |
| 19 | [Реестр плагинов](tasks/t19_registry/stub.py) | средняя | `__init_subclass__`, фабрика, `csv`/`json` |
| 20 | [Пул потоков](tasks/t20_threads/stub.py) | средняя | `threading`, `queue`, `Future`, остановка |
| 22 | [Репозиторий на sqlite3](tasks/t22_sqlite/stub.py) | средняя | параметры SQL, транзакции, миграции |
| 23 | [Роутер запросов](tasks/t23_router/stub.py) | средняя | сегменты пути, приоритет, 404/405/500 |
| 27 | [memoize с LRU](tasks/t27_memoize/stub.py) | средняя | `OrderedDict`, ключ из kwargs, `Lock`, декоратор со скобками и без |
| 30 | [Перенос и выравнивание текста](tasks/t30_wrap/stub.py) | средняя | жадный перенос, `divmod`, границы слов |
| 31 | [Префиксное дерево](tasks/t31_trie/stub.py) | средняя | trie, `__slots__`, итеративный обход, подсказки по весу |
| 32 | [JSON для своих типов](tasks/t32_json/stub.py) | средняя | `default=`, `dataclass`, `Decimal`, разбор с проверкой |
| 33 | [Планировщик на куче](tasks/t33_scheduler/stub.py) | средняя | `heapq`, ленивое удаление, повторяющиеся задачи |
| 34 | [Undo/redo](tasks/t34_undo/stub.py) | средняя | паттерн «команда», группы, откат при ошибке |
| 35 | [Бинарный поиск и вариации](tasks/t35_search/stub.py) | средняя | инвариант полуинтервала, поиск по ответу, сдвинутый массив |
| 36 | [Асинхронные повторы](tasks/t36_asyncretry/stub.py) | средняя | backoff, jitter, дедлайн, `CancelledError` |
| 38 | [Дженерики и Protocol](tasks/t38_generics/stub.py) | средняя | `TypeVar(bound)`, `Protocol`, `ABC`, `ExceptionGroup` |
| 39 | [Файлы и дубликаты](tasks/t39_files/stub.py) | средняя | `pathlib`, потоковый хэш, path traversal, `tempfile` |
| 21 | [asyncio-конвейер](tasks/t21_pipeline/stub.py) | сложная | очередь с backpressure, `TaskGroup`, порядок результатов |
| 37 | [Рассылка событий в asyncio](tasks/t37_broadcast/stub.py) | сложная | очередь на подписчика, drop oldest, `async with`, закрытие |
| 40 | [Мини-шаблонизатор](tasks/t40_template/stub.py) | сложная | токенизация, дерево, экранирование, SSTI |

## Структура

```
tasks/tNN_name/
  __init__.py   подключает stub или solution (по SOLUTION=1)
  stub.py       условие и заготовка
  solution.py   решение с разбором
  test_*.py     тесты
```
