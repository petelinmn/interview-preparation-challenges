"""
РЕШЕНИЕ задачи 18. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: можно ли dataclass + __post_init__ (не ловит присваивания
после создания), pydantic, __slots__.

Разбор.
  - Дескриптор — объект с __get__/__set__/__delete__, лежащий в атрибуте КЛАССА.
    Он один на класс, поэтому значения хранятся в __dict__ экземпляра, иначе
    все экземпляры делили бы одно значение — классическая ошибка.
  - __set_name__ вызывается при создании класса и сообщает дескриптору имя,
    так что повторять строку "balance" не нужно.
  - Data-дескриптор (есть __set__) имеет приоритет над __dict__ экземпляра;
    non-data (только __get__) — наоборот, его перекрывает атрибут экземпляра.
    Поэтому для валидации нужен именно __set__.
  - property — это готовый data-дескриптор. fahrenheit реализован как
    вычисляемое свойство с сеттером; kelvin без сеттера доступен только на чтение.
  - bool является подклассом int, поэтому проверяем тип строго: bool для
    int-поля — ошибка.
  - Инвариант хранится в одном месте (celsius), производные значения
    вычисляются: не возникнет рассинхронизации.

Что спрашивают дальше: __slots__, метаклассы против __init_subclass__,
functools.cached_property.
"""


class Typed:
    def __init__(self, expected_type, *, minimum=None, maximum=None, allow_none=False):
        self.expected_type = expected_type
        self.minimum = minimum
        self.maximum = maximum
        self.allow_none = allow_none
        self.name = "?"
        self.private = "_?"

    def __set_name__(self, owner, name):
        self.name = name
        self.private = "_" + name

    def __get__(self, obj, objtype=None):
        if obj is None:
            return self
        try:
            return obj.__dict__[self.private]
        except KeyError:
            raise AttributeError(self.name) from None

    def __set__(self, obj, value):
        if value is None:
            if not self.allow_none:
                raise TypeError(f"{self.name} must not be None")
        else:
            wrong_bool = isinstance(value, bool) and self.expected_type is not bool
            if wrong_bool or not isinstance(value, self.expected_type):
                raise TypeError(f"{self.name} must be {self.expected_type.__name__}")
            if self.minimum is not None and value < self.minimum:
                raise ValueError(f"{self.name} must be >= {self.minimum}")
            if self.maximum is not None and value > self.maximum:
                raise ValueError(f"{self.name} must be <= {self.maximum}")
        obj.__dict__[self.private] = value

    def __delete__(self, obj):
        try:
            del obj.__dict__[self.private]
        except KeyError:
            raise AttributeError(self.name) from None


class Account:
    owner = Typed(str)
    balance = Typed(int, minimum=0)
    nickname = Typed(str, allow_none=True)

    def __init__(self, owner, balance=0, nickname=None):
        self.owner = owner
        self.balance = balance
        self.nickname = nickname

    @property
    def balance_formatted(self):
        return f"{self.balance:,} USD"


class Temperature:
    def __init__(self, celsius=0.0):
        self.celsius = celsius

    @property
    def celsius(self):
        return self._celsius

    @celsius.setter
    def celsius(self, value):
        if value < -273.15:
            raise ValueError("below absolute zero")
        self._celsius = float(value)

    @property
    def fahrenheit(self):
        return self._celsius * 9 / 5 + 32

    @fahrenheit.setter
    def fahrenheit(self, value):
        self.celsius = (value - 32) * 5 / 9

    @property
    def kelvin(self):
        return self._celsius + 273.15
