# Урок 4. Словари и множества

Время: ~40 минут. Примеры: [test_demo.py](test_demo.py) (`-k l04_dicts.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| `Dictionary<K, V>` | `dict`: `{"a": 1}`; порядок **вставки сохраняется** (гарантия языка) |
| `d[k]` (нет ключа — `KeyNotFoundException`) | `d[k]` — `KeyError`; безопасно: `d.get(k)`, `d.get(k, default)` |
| `d.TryGetValue(k, out v)` | `v = d.get(k)`; наличие ключа: `k in d` |
| `d[k] = v` / `d.Add(k, v)` | `d[k] = v` (всегда перезаписывает); `d.setdefault(k, v)` |
| `d.Remove(k)` | `del d[k]` (KeyError), `d.pop(k, None)` |
| `foreach (var (k, v) in d)` | `for k, v in d.items():`; `d.keys()`, `d.values()` |
| `GetOrAdd` / `TryAdd` | `d.setdefault(k, []).append(x)` или `collections.defaultdict(list)` |
| `HashSet<T>` | `set`: `{1, 2}`; **пустое** множество — `set()` (а `{}` — это пустой dict) |
| `a.Intersect(b)`, `Union`, `Except` | `a & b`, `a \| b`, `a - b`, `a ^ b` |
| `ImmutableDictionary`, `ReadOnlySet` | `types.MappingProxyType(d)`, `frozenset` |
| ключи — любой тип с `GetHashCode` | ключ должен быть **хешируемым**: `str`, числа, `tuple` из хешируемых; `list`, `dict`, `set` нельзя |
| LINQ `GroupBy`, `ToDictionary` | `defaultdict`, `Counter`, включения словарей |

## Главное

**API словаря.** Создание: `{"a": 1}`, `dict(a=1)`, `dict(pairs)`, `dict.fromkeys(keys, 0)`. Объединение: `{**a, **b}` или `a | b` (3.9+; при совпадении ключей выигрывает правый). `d.update(other)` — на месте.

**Порядок.** Обход идёт в порядке вставки; перезапись значения порядок не меняет. Для сортировки: `sorted(d)` (ключи), `sorted(d.items(), key=lambda kv: kv[1])`.

**Нельзя менять размер словаря во время обхода:** `RuntimeError: dictionary changed size during iteration`. Итерируйся по копии: `for k in list(d):`.

**`collections`**:
* `defaultdict(list)` — отсутствующий ключ создаётся фабрикой при первом обращении;
* `Counter("hello")` — подсчёт, `most_common(n)`, арифметика счётчиков;
* `OrderedDict` — почти не нужен после 3.7.

**Множества** дают O(1) проверку принадлежности: `x in some_set` быстрее, чем `x in some_list`. Идиома дедупликации с сохранением порядка: `list(dict.fromkeys(xs))`.

**Хешируемость.** Изменяемые объекты нельзя использовать ключами. Свой класс с `__eq__` без `__hash__` тоже не хешируем (урок 7). Кортеж `(1, [2])` не хешируем из-за списка внутри.

**`in` для словаря** проверяет ключи. Проверка значения: `v in d.values()` (O(n)).

**`d[k]` против `d.get(k)`**: `get` возвращает `None`, когда ключа нет; если значения могут быть `None`, отличай через `k in d` или сторожевое значение.

## Упражнения

В [stub.py](stub.py): `word_count`, `group_by_len`, `unique_in_order`, `invert_multi`, `merge_sum`, `first_repeated`, `deep_get`. Эталон: `SOLUTION=1 ... -k l04_dicts`.
