"""
Задача 18: свойства, дескрипторы и валидация атрибутов

Контекст. В моделях данных поля должны проверяться при КАЖДОМ присваивании, а
не только в конструкторе.

Требования:
  1. Дескриптор Typed(expected_type, *, minimum=None, maximum=None, allow_none=False)
     — «данные»-дескриптор для атрибутов класса. Использует __set_name__, чтобы
     узнать имя поля, и хранит значение в instance.__dict__ под приватным
     ключом "_имя" (не в самом дескрипторе — иначе значение будет общим для
     всех экземпляров!).
       - при присваивании проверяется тип (bool не считается int); неверный тип
         -> TypeError с именем поля в сообщении; вне границ -> ValueError;
       - None допустим только при allow_none=True;
       - чтение у класса (Model.field) возвращает сам дескриптор;
       - чтение у экземпляра без значения -> AttributeError;
       - del instance.field удаляет значение.
  2. Класс Account с полями: owner = Typed(str), balance = Typed(int, minimum=0),
     nickname = Typed(str, allow_none=True). __init__(owner, balance=0,
     nickname=None).
  3. Свойство Account.balance_formatted (property): "1,234 USD" — разделитель
     тысяч запятой.
  4. Класс Temperature с property celsius (хранится), fahrenheit (вычисляется,
     с сеттером), kelvin (только чтение). Абсолютный нуль: значение ниже
     -273.15 °C -> ValueError.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (dataclass/pydantic вместо дескрипторов?)
  - Чем data-дескриптор отличается от non-data? Почему порядок поиска атрибута
    важен (__dict__ экземпляра против дескриптора класса)?
  - Как работает property под капотом?
  - Почему значение нельзя хранить в самом дескрипторе?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t18

Подсказки:
  1. __get__(self, obj, objtype=None): если obj is None — return self.
  2. __set_name__(self, owner, name): self.private = "_" + name.
"""


class Typed:
    pass


class Account:
    pass


class Temperature:
    pass
