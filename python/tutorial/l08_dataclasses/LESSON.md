# Урок 8. `dataclass`, `Enum`, `NamedTuple`

Время: ~40 минут. Примеры: [test_demo.py](test_demo.py) (`-k l08_dataclasses.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| `record Person(string Name, int Age);` | `@dataclass(frozen=True) class Person: name: str; age: int` |
| `with` выражение | `dataclasses.replace(p, age=31)` |
| автоматический `Equals`/`GetHashCode`/`ToString` | `@dataclass` генерирует `__init__`, `__repr__`, `__eq__` (`frozen=True` ещё и `__hash__`) |
| `readonly` / `init`-свойства | `frozen=True` → присваивание полю даёт `FrozenInstanceError` |
| значение по умолчанию `= new List<>()` | `field(default_factory=list)` — **нельзя** писать `tags: list = []` (ValueError) |
| конструктор с проверкой | `__post_init__(self)` — вызывается после сгенерированного `__init__` |
| `IComparable` | `@dataclass(order=True)`: сравнение по полям в порядке объявления |
| `enum Color { Red, Green }` | `class Color(Enum): RED = "r"; GREEN = "g"` |
| `[Flags] enum` | `enum.Flag` / `enum.IntFlag` |
| `Enum.Parse`, `Enum.TryParse` | `Color("r")` (по значению, `ValueError`), `Color["RED"]` (по имени, `KeyError`) |
| `Enum.GetValues` | `list(Color)` |
| `ValueTuple` с именами | `NamedTuple` — кортеж с именованными полями |

## Главное

**`@dataclass`** по аннотациям полей генерирует шаблонный код. Параметры: `frozen=True` (неизменяемый, хешируемый), `order=True` (`<`, `>`), `slots=True` (экономия памяти), `kw_only=True` (поля только по имени), `eq=False`. Поля со значениями по умолчанию идут **после** полей без них.

**`field()`**: `field(default_factory=list)` создаёт новый список на каждый объект; `field(default=0, repr=False, compare=False)`; `field(init=False)` для вычисляемых полей (задавай в `__post_init__`). Преобразования: `asdict(obj)`, `astuple(obj)`, `fields(cls)`, `replace(obj, x=1)`.

**Копирование.** `frozen=True` — поверхностно: список внутри замороженного объекта по-прежнему изменяем. Для неизменяемости используй `tuple` вместо `list`.

**`Enum`.** Члены — единственные экземпляры класса: сравнивай через `is` / `==`. У члена есть `.name` и `.value`. `auto()` подставляет значения сам. Члены **хешируемы** и подходят в ключи словарей. Нельзя создать новый член вне определения. `IntEnum` — члены ведут себя как `int` (сравнение, арифметика); `StrEnum` (3.11+) — как `str`. Методы можно добавлять в тело перечисления.

**`NamedTuple`.** Кортеж с полями: `class Version(NamedTuple): major: int; minor: int; patch: int = 0`. Распаковывается, сравнивается как кортеж, неизменяем, занимает мало памяти. Подходит для лёгких значений без поведения.

**Что выбрать.** Простые данные → `dataclass`; неизменяемое значение-ключ → `dataclass(frozen=True)` или `NamedTuple`; закрытый набор констант → `Enum`; произвольные словари (JSON) → `TypedDict` для подсказок типов.

**Аннотации в dataclass не проверяются во время выполнения**: `Person(name=5, age="x")` не упадёт. Для валидации используй `__post_init__` (или внешние библиотеки, такие как `pydantic`).

## Упражнения

В [stub.py](stub.py) пять заготовок: классы без декораторов и методы с `NotImplementedError`. Твоя задача: оформить `Money` и `Task` как dataclass, `Color`/`Priority` как перечисления, `Version` как `NamedTuple`. Эталон: `SOLUTION=1 ... -k l08_dataclasses`.
