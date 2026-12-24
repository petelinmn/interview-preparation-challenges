"""
Задача 9: CSV и агрегация

Контекст. Выгрузка продаж приходит CSV-текстом с колонками
    date,region,product,qty,price
Нужно построить отчёты. Используй модуль csv (не split(",")): в полях бывают
запятые в кавычках.

Требования:
  1. read_sales(text) -> list[Sale]; Sale — dataclass (date: datetime.date,
     region, product, qty: int, price: Decimal). Первая строка — заголовок.
     Строки с неверным числом колонок или нечисловыми qty/price/date
     пропускаются. Пробелы вокруг значений обрезаются.
  2. revenue_by_region(sales) -> dict[str, Decimal]: сумма qty*price по регионам,
     ключи в порядке убывания выручки (равенство — по имени).
  3. best_product_per_region(sales) -> dict[str, str]: продукт с наибольшей
     выручкой в регионе (равенство — по имени продукта по возрастанию).
  4. monthly_totals(sales) -> dict[str, Decimal]: ключ "YYYY-MM", по возрастанию.
  5. Деньги — только Decimal, не float.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Размер файла, потоковое чтение,
    отрицательные qty как возвраты?)
  - Почему 0.1 + 0.2 != 0.3 для float и как с этим живёт Decimal?
  - Зачем io.StringIO для csv?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t09

Подсказки:
  1. csv.DictReader(io.StringIO(text), skipinitialspace=True).
  2. defaultdict(Decimal) для сумм.
  3. date.fromisoformat и Decimal(str) бросают ValueError / InvalidOperation.
"""
import csv  # noqa: F401
import io  # noqa: F401
from dataclasses import dataclass
from datetime import date
from decimal import Decimal


@dataclass
class Sale:
    date: date
    region: str
    product: str
    qty: int
    price: Decimal


def read_sales(text):
    raise NotImplementedError


def revenue_by_region(sales):
    raise NotImplementedError


def best_product_per_region(sales):
    raise NotImplementedError


def monthly_totals(sales):
    raise NotImplementedError
