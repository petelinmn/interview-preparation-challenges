"""Урок 18. Итоговый проект: учёт склада. Условие и правила — в LESSON.md.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l18_capstone
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l18_capstone
"""


class InventoryError(Exception):
    """Базовая ошибка склада (готова)."""


class UnknownItem(InventoryError):
    """Товара нет на складе (готова)."""


class InsufficientStock(InventoryError):
    """Остатка не хватает (готова)."""


def format_money(value):
    """Decimal -> строка с двумя знаками после запятой, округление «половина вверх»: Decimal("0.005") -> "0.01",
    Decimal("2") -> "2.00", Decimal("-1.5") -> "-1.50".
    """
    raise NotImplementedError


class Inventory:
    def __init__(self):
        raise NotImplementedError

    def add(self, name, qty, price):
        """Добавить товар (правила — в LESSON.md)."""
        raise NotImplementedError

    def remove(self, name, qty):
        """Списать товар (правила — в LESSON.md)."""
        raise NotImplementedError

    def total(self):
        """Общая стоимость склада как Decimal."""
        raise NotImplementedError

    def items(self):
        """[(name, qty, price)], отсортировано по имени."""
        raise NotImplementedError


def run_script(text):
    """Выполнить скрипт команд и вернуть список строк вывода (правила — в LESSON.md)."""
    raise NotImplementedError
