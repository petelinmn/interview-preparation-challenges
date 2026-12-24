"""
РЕШЕНИЕ задачи 4. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру:
  - Вложенные транзакции и savepoint-ы? Здесь нет.
  - Нужна ли async-версия (__aenter__/__aexit__)?

Разбор.
  - with вызывает __enter__, а при выходе — __exit__(тип, значение, traceback);
    при отсутствии ошибки все три равны None. Если __exit__ вернул истинное
    значение, исключение подавляется; у нас всегда False/None, поэтому оно
    пробрасывается дальше.
  - Транзакция работает с глубокой копией: вложенные списки и словари тоже
    изолированы. При откате store не меняется, так как мы ничего в него не писали.
  - Запись в store делаем clear() + update(), а не присваиваем: вызывающий держит
    ссылку на тот же словарь, и новый объект подменить нельзя.
  - contextmanager превращает генератор в менеджер: код до yield — __enter__,
    после — __exit__. Исключение из блока with выбрасывается внутри генератора
    в точке yield, поэтому try/finally гарантирует очистку; без finally код
    после yield при ошибке не выполнился бы.
  - Для suppress_and_collect исключение ловим в except и не пробрасываем —
    это и есть подавление. Остальные типы просто не перехватываются.

Что обычно спрашивают дальше:
  - contextlib.ExitStack, suppress, closing, asynccontextmanager.
  - Как реализовать блокировку/файл/соединение с БД как менеджер контекста?
"""
import contextlib
import copy


class Transaction:
    def __init__(self, store):
        self._store = store
        self.data = None
        self._used = False

    def __enter__(self):
        if self._used:
            raise RuntimeError("transaction already used")
        self._used = True
        self.data = copy.deepcopy(self._store)
        return self

    def __exit__(self, exc_type, exc, tb):
        if exc_type is None:
            self._store.clear()
            self._store.update(self.data)
        return False


class _Timing:
    elapsed = None


def timer(clock):
    return _timer(clock)


@contextlib.contextmanager
def _timer(clock):
    timing = _Timing()
    start = clock()
    try:
        yield timing
    finally:
        timing.elapsed = clock() - start


@contextlib.contextmanager
def suppress_and_collect(errors, *exc_types):
    types = exc_types or (Exception,)
    try:
        yield
    except types as error:
        errors.append(error)
