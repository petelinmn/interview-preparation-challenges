"""Урок 7. Классы.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l07_classes
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l07_classes
"""


class InsufficientFunds(Exception):
    """Недостаточно средств. Готовый класс: пользуйся им в Account.withdraw."""

    def __init__(self, needed, available):
        super().__init__(f"need {needed}, available {available}")
        self.needed = needed
        self.available = available


class Rect:
    """Прямоугольник со сторонами w и h (атрибуты экземпляра).

    * Rect(3, 4); Rect.square(5) == Rect(5, 5) (classmethod);
    * area(), perimeter(), is_square() — обычные методы;
    * scale(k) умножает обе стороны на месте и ничего не возвращает;
    * fits_into(other): обе стороны не больше сторон other;
    * __repr__ вида "Rect(3, 4)", __eq__ по размерам (с чужим типом — NotImplemented).
    """

    def __init__(self, w, h):
        raise NotImplementedError

    @classmethod
    def square(cls, side):
        raise NotImplementedError

    def area(self):
        raise NotImplementedError

    def perimeter(self):
        raise NotImplementedError

    def is_square(self):
        raise NotImplementedError

    def scale(self, k):
        raise NotImplementedError

    def fits_into(self, other):
        raise NotImplementedError

    def __repr__(self):
        raise NotImplementedError

    def __eq__(self, other):
        raise NotImplementedError


class Ticker:
    """Счётчик. `value` — свойство ТОЛЬКО для чтения (присвоение -> AttributeError).

    * Ticker() начинается с 0; incr() увеличивает на 1 и возвращает новое значение;
    * reset() сбрасывает в 0.
    """

    def __init__(self):
        raise NotImplementedError

    @property
    def value(self):
        raise NotImplementedError

    def incr(self):
        raise NotImplementedError

    def reset(self):
        raise NotImplementedError


class Account:
    """Банковский счёт.

    * Account(owner, balance=0); отрицательный начальный баланс -> ValueError;
    * balance — свойство только для чтения, owner — обычный атрибут;
    * deposit(amount): amount <= 0 -> ValueError; иначе добавляет;
    * withdraw(amount): amount <= 0 -> ValueError; amount > баланса ->
      InsufficientFunds(needed=amount, available=баланс), баланс не меняется.
    """

    def __init__(self, owner, balance=0):
        raise NotImplementedError

    @property
    def balance(self):
        raise NotImplementedError

    def deposit(self, amount):
        raise NotImplementedError

    def withdraw(self, amount):
        raise NotImplementedError


class Vec2:
    """Двумерный вектор.

    * Vec2(x, y), атрибуты x, y; __repr__ "Vec2(1, 2)"; __eq__ и __hash__ по координатам;
    * сложение/вычитание векторов, умножение на число СПРАВА и СЛЕВА (v * 2 и 2 * v),
      унарный минус; для чужих типов операторы возвращают NotImplemented;
    * abs(v) — длина (math.hypot); bool(v) ложен только для нулевого вектора;
    * итерация даёт x, затем y (работает распаковка `x, y = v`).
    """

    def __init__(self, x, y):
        raise NotImplementedError

    def __repr__(self):
        raise NotImplementedError

    def __eq__(self, other):
        raise NotImplementedError

    def __hash__(self):
        raise NotImplementedError

    def __add__(self, other):
        raise NotImplementedError

    def __sub__(self, other):
        raise NotImplementedError

    def __mul__(self, k):
        raise NotImplementedError

    def __rmul__(self, k):
        raise NotImplementedError

    def __neg__(self):
        raise NotImplementedError

    def __abs__(self):
        raise NotImplementedError

    def __bool__(self):
        raise NotImplementedError

    def __iter__(self):
        raise NotImplementedError


class Temperature:
    """Температура, хранится в градусах Цельсия.

    * Temperature(celsius); значение ниже -273.15 -> ValueError (в конструкторе и в сеттере);
    * свойство celsius (чтение/запись с проверкой);
    * свойство fahrenheit (чтение/запись): F = C * 9 / 5 + 32;
    * свойство kelvin только для чтения: K = C + 273.15;
    * classmethod from_fahrenheit(f) создаёт объект по градусам Фаренгейта.
    """

    def __init__(self, celsius):
        raise NotImplementedError

    @property
    def celsius(self):
        raise NotImplementedError

    @celsius.setter
    def celsius(self, value):
        raise NotImplementedError

    @property
    def fahrenheit(self):
        raise NotImplementedError

    @fahrenheit.setter
    def fahrenheit(self, value):
        raise NotImplementedError

    @property
    def kelvin(self):
        raise NotImplementedError

    @classmethod
    def from_fahrenheit(cls, f):
        raise NotImplementedError
