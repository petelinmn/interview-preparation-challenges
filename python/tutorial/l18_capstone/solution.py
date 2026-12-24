"""Решение урока 18.

Разбор:
  * Исключения — обычная иерархия: ловить можно по базовому InventoryError.
  * format_money: quantize с ROUND_HALF_UP; f-строка `:.2f` для Decimal округляет к чётному.
  * Inventory хранит {имя: [количество, цена]}; проверки аргументов вынесены в маленькие функции,
    чтобы add/remove и run_script давали одинаковые сообщения.
  * run_script: таблица «команда -> обработчик» вместо цепочки if; ошибки (InventoryError, ValueError)
    ловятся ВНУТРИ цикла по строкам, поэтому одна плохая строка не останавливает скрипт.
    enumerate(..., start=1) даёт номера строк.
"""
from decimal import ROUND_HALF_UP, Decimal, InvalidOperation


class InventoryError(Exception):
    """Базовая ошибка склада."""


class UnknownItem(InventoryError):
    """Товара нет на складе."""


class InsufficientStock(InventoryError):
    """Остатка не хватает."""


def format_money(value):
    return str(Decimal(value).quantize(Decimal("0.01"), rounding=ROUND_HALF_UP))


def _name(name):
    cleaned = name.strip().lower()
    if not cleaned:
        raise ValueError("empty name")
    return cleaned


def _check_qty(qty):
    if isinstance(qty, bool) or not isinstance(qty, int) or qty <= 0:
        raise ValueError("quantity must be positive")


def _to_price(price):
    try:
        value = price if isinstance(price, Decimal) else Decimal(str(price))
    except InvalidOperation:
        raise ValueError(f"invalid price: {price}") from None
    if not value.is_finite():
        raise ValueError(f"invalid price: {price}")
    if value < 0:
        raise ValueError("price must not be negative")
    return value


class Inventory:
    def __init__(self):
        self._items = {}

    def add(self, name, qty, price):
        key = _name(name)
        _check_qty(qty)
        value = _to_price(price)
        current = self._items.get(key)
        self._items[key] = [(current[0] if current else 0) + qty, value]

    def remove(self, name, qty):
        key = _name(name)
        _check_qty(qty)
        current = self._items.get(key)
        if current is None:
            raise UnknownItem(f"unknown item: {key}")
        if current[0] < qty:
            raise InsufficientStock(f"not enough {key}: have {current[0]}, need {qty}")
        current[0] -= qty
        if current[0] == 0:
            del self._items[key]

    def total(self):
        return sum((qty * price for qty, price in self._items.values()), Decimal(0))

    def items(self):
        return [(name, qty, price) for name, (qty, price) in sorted(self._items.items())]


_USAGE = {
    "add": "add NAME QTY PRICE",
    "remove": "remove NAME QTY",
    "total": "total",
    "list": "list",
}


def _parse_qty(text):
    try:
        return int(text)
    except ValueError:
        raise ValueError(f"invalid quantity: {text}") from None


def _execute(inv, line):
    command, *args = line.split()
    command = command.lower()
    if command not in _USAGE:
        raise ValueError(f"unknown command: {command}")
    expected = len(_USAGE[command].split()) - 1
    if len(args) != expected:
        raise ValueError(f"usage: {_USAGE[command]}")
    if command == "add":
        inv.add(args[0], _parse_qty(args[1]), args[2])
        return []
    if command == "remove":
        inv.remove(args[0], _parse_qty(args[1]))
        return []
    if command == "total":
        return [f"total: {format_money(inv.total())}"]
    return [f"{name} x{qty} @ {format_money(price)}" for name, qty, price in inv.items()]


def run_script(text):
    inv = Inventory()
    output = []
    for number, raw in enumerate(text.splitlines(), start=1):
        line = raw.strip()
        if not line or line.startswith("#"):
            continue
        try:
            output.extend(_execute(inv, line))
        except (InventoryError, ValueError) as e:
            output.append(f"error line {number}: {e}")
    return output
