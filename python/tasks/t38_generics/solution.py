"""
РЕШЕНИЕ задачи 38. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: версия Python (PEP 695 синтаксис class Repo[T]), строгость
mypy, асинхронная версия репозитория.

Разбор.
  - Protocol — структурная («утиная») типизация для проверяльщика типов:
    любой класс с атрибутом id: int подходит, наследовать не нужно. ABC —
    номинальная: явное наследование и принудительные абстрактные методы во время
    выполнения.
  - TypeVar с bound=HasId: репозиторий работает с любым типом, у которого есть
    id, и возвращает ТОТ ЖЕ тип (не HasId) — проверяльщик знает, что get()
    вернёт Product, а не «что-то с id».
  - Generic[T] — параметризация классов; во время выполнения аннотации
    стираются (нет проверки типов), их читают mypy/pyright и get_type_hints.
  - runtime_checkable разрешает isinstance(obj, Closeable), но проверяет лишь
    наличие метода close, а не его сигнатуру.
  - close_all собирает ошибки и бросает ExceptionGroup после обхода всех
    объектов: один сломанный ресурс не должен оставлять остальные открытыми.
  - Словарь dict сохраняет порядок вставки — «порядок добавления» бесплатен.

Что спрашивают дальше: ParamSpec и Concatenate, TypedDict, dataclass+Generic,
overload, TypeGuard, как внедрять mypy в CI.
"""
import abc
from collections.abc import Callable, Iterable, Iterator
from typing import Generic, Protocol, TypeVar, runtime_checkable


class HasId(Protocol):
    id: int


T = TypeVar("T", bound=HasId)
K = TypeVar("K")
D = TypeVar("D")


class NotFoundError(LookupError):
    def __init__(self, id):
        super().__init__(f"not found: {id}")
        self.id = id


class Repository(abc.ABC, Generic[T]):
    @abc.abstractmethod
    def add(self, item: T) -> T: ...

    @abc.abstractmethod
    def get(self, id: int) -> T | None: ...

    @abc.abstractmethod
    def update(self, item: T) -> None: ...

    @abc.abstractmethod
    def delete(self, id: int) -> bool: ...

    @abc.abstractmethod
    def find(self, predicate: Callable[[T], bool]) -> list[T]: ...

    @abc.abstractmethod
    def __len__(self) -> int: ...

    @abc.abstractmethod
    def __iter__(self) -> Iterator[T]: ...

    @abc.abstractmethod
    def __contains__(self, id: object) -> bool: ...

    def get_or_raise(self, id: int) -> T:
        item = self.get(id)
        if item is None:
            raise NotFoundError(id)
        return item


class InMemoryRepository(Repository[T]):
    def __init__(self) -> None:
        self._items: dict[int, T] = {}

    def add(self, item: T) -> T:
        if item.id in self._items:
            raise ValueError(f"duplicate id: {item.id}")
        self._items[item.id] = item
        return item

    def get(self, id: int) -> T | None:
        return self._items.get(id)

    def update(self, item: T) -> None:
        if item.id not in self._items:
            raise NotFoundError(item.id)
        self._items[item.id] = item

    def delete(self, id: int) -> bool:
        return self._items.pop(id, None) is not None

    def find(self, predicate: Callable[[T], bool]) -> list[T]:
        return [item for item in self._items.values() if predicate(item)]

    def __len__(self) -> int:
        return len(self._items)

    def __iter__(self) -> Iterator[T]:
        return iter(list(self._items.values()))

    def __contains__(self, id: object) -> bool:
        return id in self._items


def group_by(items: Iterable[T], key: Callable[[T], K]) -> dict[K, list[T]]:
    groups: dict[K, list[T]] = {}
    for item in items:
        groups.setdefault(key(item), []).append(item)
    return groups


def first(items: Iterable[T], default: D = None) -> "T | D":
    for item in items:
        return item
    return default


@runtime_checkable
class Closeable(Protocol):
    def close(self) -> None: ...


def close_all(*things: object) -> list[object]:
    not_closed: list[object] = []
    errors: list[Exception] = []
    for thing in things:
        if not isinstance(thing, Closeable):
            not_closed.append(thing)
            continue
        try:
            thing.close()
        except Exception as error:
            errors.append(error)
    if errors:
        raise ExceptionGroup("close_all failed", errors)
    return not_closed
