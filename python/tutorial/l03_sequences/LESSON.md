# Урок 3. Списки, кортежи, срезы

Время: ~40 минут. Примеры: [test_demo.py](test_demo.py) (`-k l03_sequences.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| `List<T>` | `list`: `[1, 2, 3]`, элементы **любых** типов в одном списке |
| `int[]` | `list` (массивы из `array`/`numpy` для особых случаев) |
| `(int, string)` / `ValueTuple` | `tuple` — неизменяемый, хешируемый (можно ключом словаря) |
| `list.Add(x)`, `Insert(i, x)`, `RemoveAt(i)` | `append(x)`, `insert(i, x)`, `pop(i)` / `del xs[i]` |
| `list.Remove(x)` | `remove(x)` (первое вхождение; `ValueError`, если нет) |
| `list.Count` | `len(xs)` |
| `list.Contains(x)`, `IndexOf` | `x in xs`, `xs.index(x)` (O(n)) |
| `list.Sort()`, `OrderBy` | `xs.sort()` на месте, `sorted(xs)` — новый список; `key=` вместо компаратора |
| `list.Reverse()` | `xs.reverse()`, `reversed(xs)`, `xs[::-1]` |
| `list.GetRange(a, n)` | `xs[a:a + n]` |
| `Enumerable.Range`, `Zip`, `Select((x, i) => ...)` | `range`, `zip`, `enumerate` |
| `Array.BinarySearch` | `bisect.bisect_left(xs, x)` |
| `xs.Concat(ys)` | `xs + ys`, `[*xs, *ys]`, `xs.extend(ys)` |

## Главное

**Списки изменяемы и присваиваются по ссылке.** `b = a` не копирует: обе переменные указывают на один список. Копия: `a.copy()`, `a[:]`, `list(a)` (**поверхностная**, вложенные списки остаются общими), глубокая — `copy.deepcopy`.

**Ловушка «матрица».** `grid = [[0] * 3] * 3` создаёт три ссылки на **один** внутренний список: `grid[0][0] = 1` меняет все строки. Правильно: `[[0] * 3 for _ in range(3)]`.

**Срезы.** `xs[a:b:step]`, отрицательные индексы со конца. Срез создаёт **новый** список (копия части). Присваивание срезу: `xs[1:3] = [9, 9, 9]`, удаление: `del xs[::2]`. Выход за границы среза не бросает ошибку, а вот одиночный `xs[10]` — `IndexError`.

**Распаковка.** `a, b = pair`, `first, *rest = xs`, `*init, last = xs`, `for i, (k, v) in enumerate(pairs)`. Звёздочка в вызове: `f(*args)`.

**Сортировка.** `sorted(xs, key=len, reverse=True)`, `xs.sort(key=lambda p: (p.age, p.name))`. Сортировка **устойчива** (равные ключи сохраняют порядок), сложность O(n log n). Ключ вычисляется один раз на элемент.

**`bisect`** работает с отсортированными списками: `bisect.insort(xs, x)` вставляет с сохранением порядка, `bisect_left/right` ищут позицию.

**Производительность.** `append`/`pop()` с конца — O(1); `insert(0, x)`, `pop(0)`, `x in xs` — O(n). Для очереди с обоих концов используй `collections.deque`.

**Кортежи.** Неизменяемые (но могут содержать изменяемые объекты), хешируются; идиоматичный способ вернуть несколько значений. Кортеж из одного элемента: `(1,)` (запятая обязательна).

## Упражнения

В [stub.py](stub.py): `chunk`, `rotate`, `dedup_consecutive`, `moving_sums`, `insert_sorted`, `flatten_once`, `second_largest`. Эталон: `SOLUTION=1 ... -k l03_sequences`.
