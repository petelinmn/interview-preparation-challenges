"""
Задача 29: кошелёк — свои исключения и точные деньги

Контекст. Кошелёк хранит деньги в нескольких валютах. Ошибки должны быть
типизированными, чтобы вызывающий код реагировал на разные причины по-разному.

Требования:
  1. Иерархия исключений: WalletError(Exception) — базовое;
     InsufficientFunds(WalletError) с атрибутами currency, balance, requested;
     UnknownCurrency(WalletError, ValueError); InvalidAmount(WalletError, ValueError).
     Объяви эти классы в модуле заготовки сам.
  2. Wallet(currencies=("USD", "EUR")) — разрешённые валюты (коды в верхнем
     регистре). Баланс — decimal.Decimal, начальный 0 в каждой валюте.
  3. deposit(currency, amount) / withdraw(currency, amount): amount — Decimal,
     int или строка ("10.50"); float -> TypeError (неточен!). amount <= 0 или
     более двух знаков после запятой -> InvalidAmount. Код валюты без учёта
     регистра ("usd"). Неизвестная валюта -> UnknownCurrency.
     withdraw больше баланса -> InsufficientFunds (баланс не меняется).
  4. balance(currency) -> Decimal с двумя знаками (quantize): Decimal("10.50").
  5. transfer(other, currency, amount): атомарно переводит в другой Wallet
     (любая ошибка -> ни одного изменения у обоих).
  6. История: history -> список неизменяемых записей (namedtuple/dataclass
     Transaction(kind, currency, amount)), kind: "deposit" | "withdraw" |
     "transfer_out" | "transfer_in". Возвращается КОПИЯ списка.
  7. convert(currency_from, currency_to, amount, rate): списывает amount в
     первой валюте и зачисляет amount*rate (округление ROUND_HALF_EVEN до 0.01)
     во второй, атомарно.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Потокобезопасность? Округление?
    Хранить в копейках int или Decimal?)
  - Почему float для денег — ошибка (0.1 + 0.2)?
  - Зачем иерархия исключений и множественное наследование от ValueError?
  - Как сделать атомарность (сначала проверить, потом менять)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t29

Подсказки:
  1. Decimal(str(x)) для строк; для int Decimal(x).
  2. amount.as_tuple().exponent < -2 — больше двух знаков.
"""


class WalletError(Exception):
    pass


class Wallet:
    def __init__(self, currencies=("USD", "EUR")):
        raise NotImplementedError
