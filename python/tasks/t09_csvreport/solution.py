"""
РЕШЕНИЕ задачи 9. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: размер файла (читать потоком), возвраты (qty < 0),
валюта и округление.

Разбор.
  - csv-модуль корректно обрабатывает кавычки и запятые внутри полей; ручной
    split(",") ломается на "Smith, John".
  - Decimal из строки точен; float давал бы ошибки округления в копейках.
    Decimal("abc") бросает InvalidOperation (наследник ArithmeticError, а не
    ValueError!), поэтому ловим оба.
  - DictReader: строки с лишними колонками получают ключ None, а с
    недостающими — значение None: так отсекаем неверную длину.
  - Для сортировки с тай-брейком используем ключ (-значение, имя).
  - Плохие строки пропускаем, но хорошо бы их считать или логировать.

Что спрашивают дальше: pandas против чистого Python, потоковая агрегация
на гигабайтах, память под список Sale (slots=True).
"""
import csv
import io
from collections import defaultdict
from dataclasses import dataclass
from datetime import date
from decimal import Decimal, InvalidOperation


@dataclass
class Sale:
    date: date
    region: str
    product: str
    qty: int
    price: Decimal


def read_sales(text):
    sales = []
    for row in csv.DictReader(io.StringIO(text), skipinitialspace=True):
        if None in row or None in row.values():
            continue
        try:
            sales.append(
                Sale(
                    date.fromisoformat(row["date"].strip()),
                    row["region"].strip(),
                    row["product"].strip(),
                    int(row["qty"].strip()),
                    Decimal(row["price"].strip()),
                )
            )
        except (ValueError, InvalidOperation, KeyError):
            continue
    return sales


def _ranked(totals):
    return dict(sorted(totals.items(), key=lambda item: (-item[1], item[0])))


def revenue_by_region(sales):
    totals = defaultdict(Decimal)
    for s in sales:
        totals[s.region] += s.qty * s.price
    return _ranked(totals)


def best_product_per_region(sales):
    per = defaultdict(lambda: defaultdict(Decimal))
    for s in sales:
        per[s.region][s.product] += s.qty * s.price
    return {region: next(iter(_ranked(products))) for region, products in per.items()}


def monthly_totals(sales):
    totals = defaultdict(Decimal)
    for s in sales:
        totals[s.date.strftime("%Y-%m")] += s.qty * s.price
    return dict(sorted(totals.items()))
