# Урок 14. Стандартная библиотека: `collections`, `heapq`, `functools`, `statistics`

Время: ~40 минут. Примеры: [test_demo.py](test_demo.py) (`-k l14_stdlib.test_demo -v`), упражнения: [stub.py](stub.py).

Python славится принципом «batteries included»: многое, ради чего в .NET подключают NuGet-пакет, уже есть в стандартной библиотеке. В этом уроке — структуры данных и алгоритмы, чаще всего нужные в задачах и на собеседованиях.

## C# → Python

| C# | Python |
|---|---|
| `Dictionary<K, List<V>>` с `TryGetValue` | `collections.defaultdict(list)` |
| подсчёт `GroupBy(x).Select(g => (g.Key, g.Count()))` | `collections.Counter(xs)`, `most_common(n)` |
| `Queue<T>`, `LinkedList<T>`, `Deque` | `collections.deque` (`append`, `appendleft`, `pop`, `popleft`, `maxlen`) |
| `PriorityQueue<T, P>`, `SortedSet` как куча | `heapq` — минимальная куча на обычном `list` |
| `SortedList<K,V>`, бинарный поиск | `bisect` + список; `sortedcontainers` — внешний пакет |
| `LinkedHashMap` / LRU кэш | `collections.OrderedDict` (`move_to_end`, `popitem(last=False)`) или `functools.lru_cache` |
| `Tuple` с именами | `collections.namedtuple`, `typing.NamedTuple` |
| `Math.*`, `Average`, `Median` | `math`, `statistics.mean/median/stdev` |
| `Random` | `random` (`seed`, `choice`, `shuffle`, `sample`) |
| `Stopwatch` | `time.perf_counter()` |
| `Comparer<T>` | `key=` для `sorted`, `functools.cmp_to_key`, `operator.itemgetter/attrgetter` |
| `Guid.NewGuid()` | `uuid.uuid4()` |

## Главное

**`heapq`** — куча-минимум на списке: `heappush`, `heappop`, `heapify`, `nsmallest(k, xs)`, `nlargest`, `merge(*sorted_iterables)` (ленивое слияние отсортированных последовательностей). Максимум: клади `-x` или кортежи `(-priority, item)`. В кортежах при равных приоритетах сравниваются следующие элементы — добавляй счётчик для устойчивости.

**`deque`** — O(1) с обоих концов; `deque(maxlen=n)` сам выталкивает старые элементы (скользящее окно). **`OrderedDict`** запоминает порядок и умеет `move_to_end`: основа LRU-кэша.

**`Counter`**: `Counter(words).most_common(3)`; сложение/вычитание счётчиков; `.update(iterable)`; при равных счётчиках `most_common` сохраняет порядок первого появления (не алфавитный!).

**`functools`**: `lru_cache`, `cache`, `partial`, `reduce`, `cmp_to_key`, `total_ordering`, `cached_property`, `singledispatch`. **`operator`**: `itemgetter(1)`, `attrgetter("name")` быстрее лямбд как `key`.

**`statistics`**: `mean`, `median`, `mode`, `stdev`, `quantiles`. Пустые данные -> `StatisticsError`.

**Выбор структуры.** Нужны уникальные — `set`; порядок и повторы — `list`; очередь — `deque`; приоритет — `heapq`; быстрый поиск по ключу — `dict`.

**Алгоритмические идиомы.** Монотонная очередь для скользящего максимума (`deque` индексов), «два указателя» на отсортированных списках, словарь «видел раньше» для задач на пары.

## Упражнения

В [stub.py](stub.py): `top_n_words`, `group_anagrams`, `merge_sorted`, `k_smallest`, `sliding_max`, класс `LRUCache`. Эталон: `SOLUTION=1 ... -k l14_stdlib`.
