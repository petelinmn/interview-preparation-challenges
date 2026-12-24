# Python: задачи для live coding

Python 3.11+ (проверено на 3.13), только стандартная библиотека, тесты на `unittest`. Команды запускай из этой папки (в Windows запускай как `py -3.13`, в Linux/macOS как `python3`).

## Как работать

1. Открой `tasks/tNN_name/stub.py`: условие, вопросы интервьюеру и заготовка.
2. Реши и запусти тесты задачи: `py -3.13 -m unittest discover -t . -s tasks -k tNN`.
3. Сверься с `solution.py` (разбор в докстринге). Прогнать тесты против эталона: переменная окружения `SOLUTION=1`
   (PowerShell: `$env:SOLUTION=1`, bash: `SOLUTION=1 py -3.13 -m ...`).

Все тесты сразу: `py -3.13 -m unittest discover -t . -s tasks`.

## Задачи

| № | Задача | Сложность | Что тренирует |
|---|---|---|---|
| 1 | [Анаграммы и частоты слов](tasks/t01_groupby/stub.py) | лёгкая | `dict`, `defaultdict`, `Counter`, регулярные выражения |
| 2 | [Декораторы retry и count_calls](tasks/t02_decorators/stub.py) | лёгкая | замыкания, `functools.wraps`, декоратор с аргументами |
| 3 | [Генераторы](tasks/t03_generators/stub.py) | лёгкая | `yield`, ленивость, `deque`, ранняя валидация |
| 4 | [Менеджеры контекста](tasks/t04_context/stub.py) | средняя | `__enter__`/`__exit__`, `contextlib`, откат |
| 5 | [Склад на dataclass](tasks/t05_dataclasses/stub.py) | средняя | `dataclass`, `default_factory`, `__post_init__`, валидация |
| 6 | [asyncio: лимит и таймауты](tasks/t06_asyncio/stub.py) | средняя | `Semaphore`, `TaskGroup`, отмена задач, таймауты |

## Структура

```
tasks/tNN_name/
  __init__.py   подключает stub или solution (по SOLUTION=1)
  stub.py       условие и заготовка
  solution.py   решение с разбором
  test_*.py     тесты
```
