"""
РЕШЕНИЕ задачи 5. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру:
  - Деньги: целые копейки (как здесь) или decimal.Decimal; float — никогда.
  - Если валидация сложная, берут pydantic; для простых случаев хватает dataclass.

Разбор.
  - Изменяемые значения по умолчанию (tags: list = []) dataclass запрещает
    (ValueError при определении класса): список был бы общим для всех
    экземпляров. default_factory вызывается на каждый новый объект.
  - __post_init__ запускается после сгенерированного __init__: сюда кладут
    валидацию и нормализацию. Здесь мы приводим sku к одному виду, чтобы
    "ab-1" и " AB-1 " были одним товаром.
  - from_dict отбирает только известные поля через dataclasses.fields: лишние
    ключи из внешнего JSON не должны ломать конструктор (TypeError на
    неожиданный аргумент). Отсутствующие обязательные поля дают понятную
    ошибку с именем поля.
  - to_dict копирует список тегов: иначе вызывающий мог бы изменить внутреннее
    состояние через результат (утечка изменяемости).
  - Объединение тегов без дублей с сохранением порядка: dict.fromkeys(a + b).
  - add сохраняет объект по sku; чтобы вызывающий не мог менять хранилище
    «снаружи», get возвращает сам объект (документируйте это) или копию через
    dataclasses.replace.

Что обычно спрашивают дальше:
  - frozen=True, slots=True, order=True, kw_only=True — что дают?
  - Как проверять типы во время выполнения? (pydantic, typeguard.)
"""
from dataclasses import dataclass, field, fields


@dataclass
class Product:
    sku: str
    name: str
    price_cents: int
    tags: list[str] = field(default_factory=list)
    quantity: int = 0

    def __post_init__(self):
        self.sku = self.sku.strip().upper()
        if not self.sku:
            raise ValueError("sku must not be empty")
        if not self.name.strip():
            raise ValueError("name must not be empty")
        if self.price_cents < 0:
            raise ValueError("price_cents must be >= 0")
        if self.quantity < 0:
            raise ValueError("quantity must be >= 0")

    @classmethod
    def from_dict(cls, data):
        for required in ("sku", "name", "price_cents"):
            if required not in data:
                raise ValueError(f"missing field: {required}")
        known = {f.name for f in fields(cls)}
        return cls(**{k: v for k, v in data.items() if k in known})

    def to_dict(self):
        return {
            "sku": self.sku,
            "name": self.name,
            "price_cents": self.price_cents,
            "tags": list(self.tags),
            "quantity": self.quantity,
        }


class Inventory:
    def __init__(self):
        self._items: dict[str, Product] = {}

    def add(self, product):
        existing = self._items.get(product.sku)
        if existing is None:
            self._items[product.sku] = product
            return
        product.quantity += existing.quantity
        product.tags = list(dict.fromkeys(existing.tags + product.tags))
        self._items[product.sku] = product

    def remove(self, sku, qty):
        item = self._items[sku.strip().upper()]
        if qty > item.quantity:
            raise ValueError("not enough stock")
        item.quantity -= qty

    def get(self, sku):
        return self._items.get(sku.strip().upper())

    def total_value_cents(self):
        return sum(p.price_cents * p.quantity for p in self._items.values())

    def low_stock(self, threshold):
        return sorted(sku for sku, p in self._items.items() if p.quantity < threshold)
