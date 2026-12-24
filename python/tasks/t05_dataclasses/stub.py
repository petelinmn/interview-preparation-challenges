"""
Задача 5: dataclass, валидация и сериализация

Контекст. Сервис склада принимает товары из JSON. Нужна модель с проверками
и удобное преобразование туда и обратно.

Требования:
  1. @dataclass Product: sku: str, name: str, price_cents: int, tags: list[str]
     (по умолчанию пустой список — НЕ общий между экземплярами!), quantity: int = 0.
  2. Валидация в __post_init__ (ValueError):
       - sku непустой после strip, name непустой;
       - price_cents >= 0, quantity >= 0;
       - sku приводится к верхнему регистру и обрезается по краям.
  3. Product.from_dict(data: dict) — classmethod. Лишние ключи игнорируются,
     отсутствие обязательных (sku, name, price_cents) -> ValueError с именем
     поля в сообщении.
  4. to_dict() — обычный dict (список tags копируется).
  5. Inventory: add(product) — если sku уже есть, количество суммируется
     (остальные поля берутся от нового товара и теги объединяются без дублей,
     порядок: старые, потом новые); remove(sku, qty) уменьшает количество, при
     нехватке — ValueError, при неизвестном sku — KeyError;
     total_value_cents() — сумма price_cents * quantity;
     low_stock(threshold) — список sku с количеством < threshold, отсортирован.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Деньги: int в копейках или Decimal?
    Нужна ли неизменяемость frozen=True? pydantic вместо ручной валидации?)
  - Почему нельзя писать tags: list = [] и что делает field(default_factory=list)?
  - Чем dataclass отличается от namedtuple и обычного класса? Что генерируется?
  - Что даёт slots=True и order=True?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t05

Подсказки, если застрянешь (читай по одной):
  1. dataclasses.field(default_factory=list).
  2. В __post_init__ присваивай self.sku = self.sku.strip().upper().
  3. cls(**{k: data[k] for k in known if k in data}) для отбора известных полей.
"""
from dataclasses import dataclass, field  # noqa: F401


@dataclass
class Product:
    sku: str
    name: str
    price_cents: int

    @classmethod
    def from_dict(cls, data):
        raise NotImplementedError

    def to_dict(self):
        raise NotImplementedError


class Inventory:
    def __init__(self):
        raise NotImplementedError

    def add(self, product):
        raise NotImplementedError

    def remove(self, sku, qty):
        raise NotImplementedError

    def get(self, sku):
        raise NotImplementedError

    def total_value_cents(self):
        raise NotImplementedError

    def low_stock(self, threshold):
        raise NotImplementedError
