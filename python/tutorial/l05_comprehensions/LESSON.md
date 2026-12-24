# Урок 5. Включения (comprehensions) и генераторные выражения

Время: ~35 минут. Примеры: [test_demo.py](test_demo.py) (`-k l05_comprehensions.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python (LINQ)

| LINQ | Python |
|---|---|
| `xs.Select(x => x * x)` | `[x * x for x in xs]` |
| `xs.Where(x => x % 2 == 0)` | `[x for x in xs if x % 2 == 0]` |
| `xs.Where(...).Select(...)` | `[f(x) for x in xs if cond(x)]` |
| `SelectMany` | `[y for x in xss for y in x]` (порядок `for` как во вложенных циклах) |
| `ToDictionary(x => k, x => v)` | `{k(x): v(x) for x in xs}` |
| `ToHashSet()` | `{f(x) for x in xs}` |
| `Sum`, `Any`, `All`, `Max` с проекцией | `sum(f(x) for x in xs)`, `any(...)`, `all(...)`, `max(xs, key=f)` |
| `Enumerable.Range(0, n).Select(...)` | `[f(i) for i in range(n)]` |
| `Zip` | `[a + b for a, b in zip(xs, ys)]` |
| ленивая последовательность `IEnumerable<T>` | генераторное выражение `(f(x) for x in xs)` |
| `First(predicate)`, `FirstOrDefault` | `next((x for x in xs if cond(x)), None)` |
| `OrderBy`, `GroupBy` | `sorted(xs, key=...)`, `itertools.groupby` (после сортировки) |

## Главное

**Включения заменяют `map`/`filter`/LINQ.** Четыре вида:

```python
[expr for x in xs if cond]         # список
{expr for x in xs}                 # множество
{k: v for k, v in pairs}           # словарь
(expr for x in xs)                 # генератор: ленивый, не создаёт список
```

**Порядок записи.** `[выражение for x in xs if условие]`: сначала что получаем, потом откуда. Условие `if ... else ...` для значения ставится **перед** `for`: `["even" if x % 2 == 0 else "odd" for x in xs]`.

**Вложенные `for`** читаются слева направо, как вложенные циклы:

```python
[(x, y) for x in range(3) for y in range(x)]
```

**Генераторные выражения** не строят список: `sum(x * x for x in range(10**6))` не расходует память. Скобки можно опустить, если выражение единственный аргумент функции.

**Область видимости.** Переменная включения не «протекает» в окружающую область (в отличие от Python 2).

**Когда НЕ применять.** Если включение не помещается в одну-две строки или в нём побочные эффекты (`print`, запись в файл), пиши обычный цикл. Не используй включение ради побочных действий.

**Моржовый оператор** `:=` (3.8+) присваивает внутри выражения: `[y for x in xs if (y := f(x)) > 0]` вычисляет `f(x)` один раз.

**Полезные встроенные:** `any`, `all`, `sum`, `min`, `max` (все принимают `key=` для min/max), `map`, `filter`, `zip`, `enumerate`, `sorted`, `reversed`.

## Упражнения

В [stub.py](stub.py): `even_squares`, `transpose`, `length_map`, `pairs_summing`, `primes_up_to`, `run_length`. Каждое решается одним-двумя включениями. Эталон: `SOLUTION=1 ... -k l05_comprehensions`.
