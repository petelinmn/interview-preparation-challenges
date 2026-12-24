"""
Задача 38: типизация — дженерики и Protocol

Контекст. Слой хранения данных должен работать с разными сущностями и
хранилищами, а проверка типов (mypy/pyright) — ловить ошибки до запуска.

Требования:
  1. Protocol HasId: атрибут id: int (структурная типизация — наследовать
     от Protocol не нужно; подходит любой объект с атрибутом id).
  2. class Repository(Generic[T]) где T связан с HasId (TypeVar bound=HasId):
       add(item: T) -> T                 — id не должен повторяться (ValueError);
       get(id: int) -> T | None;
       get_or_raise(id: int) -> T        — NotFoundError(id) (наследник LookupError);
       update(item: T) -> None           — NotFoundError, если нет;
       delete(id: int) -> bool;
       find(predicate: Callable[[T], bool]) -> list[T]  — в порядке добавления;
       __len__, __iter__ (в порядке добавления), __contains__(id).
  3. class InMemoryRepository(Repository[T]): реализация в памяти — Repository
     может быть абстрактным базовым классом (abc.ABC) с @abstractmethod;
     прямое создание Repository() -> TypeError.
  4. Сигнатуры с аннотациями типов (в тестах проверяется
     typing.get_type_hints для find и get).
  5. group_by(items: Iterable[T], key: Callable[[T], K]) -> dict[K, list[T]]
     (два TypeVar), порядок ключей — по первому появлению.
  6. first(items: Iterable[T], default: D = None) -> T | D (перегрузки
     typing.overload не обязательны).
  7. @runtime_checkable Protocol Closeable с методом close(); функция
     close_all(*things: object) -> list[object]: закрывает те, что реализуют
     Closeable (isinstance), и возвращает НЕ закрытые; исключение одного close
     не мешает остальным — после всех пробрасывается ExceptionGroup
     (Python 3.11+) со всеми ошибками.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Нужна ли строгая проверка mypy в CI?
    Поддерживаемые версии Python?)
  - Что такое TypeVar с bound, Generic, Protocol, ABC — и чем структурная
    типизация отличается от номинальной?
  - Зачем runtime_checkable и в чём его ограничение (проверяет только наличие
    методов, не сигнатуры)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t38

Подсказки:
  1. T = TypeVar("T", bound=HasId).
  2. Словарь id -> item сохраняет порядок вставки.
"""
from typing import Protocol  # noqa: F401


class NotFoundError(LookupError):
    pass


class Repository:
    pass
