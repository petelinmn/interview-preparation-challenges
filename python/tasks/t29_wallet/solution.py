"""
РЕШЕНИЕ задачи 29. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: потокобезопасность (Lock), хранение в минимальных единицах
или Decimal, режим округления, многовалютные счета.

Разбор.
  - Исключения: базовый WalletError позволяет поймать «любую ошибку кошелька»,
    подклассы — реагировать по причине. Наследование ещё и от ValueError
    делает ошибку «привычной» для кода, ждущего ValueError.
  - Деньги — Decimal, строка или int: Decimal(float) увековечивает двоичную
    неточность (Decimal(0.1) = 0.1000000000000000055...), поэтому float
    отвергаем сразу.
  - Атомарность: сначала валидация и проверка баланса, затем изменения; для
    transfer изменения идут только когда обе стороны точно удадутся.
  - История возвращается копией: иначе вызывающий мог бы переписать журнал.
  - quantize(Decimal("0.01")) фиксирует два знака; ROUND_HALF_EVEN
    («банковское округление») снижает систематическую погрешность.
  - Порядок проверок важен: сначала тип суммы, потом валюта, потом значение.

Что спрашивают дальше: сверка остатков по журналу (event sourcing), идемпотентность,
Money-объект как value object.
"""
from collections import namedtuple
from decimal import ROUND_HALF_EVEN, Decimal, InvalidOperation

Transaction = namedtuple("Transaction", "kind currency amount")
_CENT = Decimal("0.01")


class WalletError(Exception):
    pass


class InsufficientFunds(WalletError):
    def __init__(self, currency, balance, requested):
        super().__init__(f"insufficient {currency}: balance {balance}, requested {requested}")
        self.currency = currency
        self.balance = balance
        self.requested = requested


class UnknownCurrency(WalletError, ValueError):
    pass


class InvalidAmount(WalletError, ValueError):
    pass


def _to_amount(value):
    if isinstance(value, float) or isinstance(value, bool):
        raise TypeError("use Decimal, int or str for money, not float")
    try:
        amount = value if isinstance(value, Decimal) else Decimal(str(value) if isinstance(value, str) else value)
    except (InvalidOperation, TypeError, ValueError) as error:
        raise InvalidAmount(f"invalid amount: {value!r}") from error
    if not amount.is_finite() or amount <= 0 or amount.as_tuple().exponent < -2:
        raise InvalidAmount(f"invalid amount: {value!r}")
    return amount


class Wallet:
    def __init__(self, currencies=("USD", "EUR")):
        self._balances = {code.upper(): Decimal("0") for code in currencies}
        self._history = []

    def _code(self, currency):
        code = currency.upper()
        if code not in self._balances:
            raise UnknownCurrency(currency)
        return code

    def deposit(self, currency, amount):
        amount = _to_amount(amount)
        code = self._code(currency)
        self._balances[code] += amount
        self._history.append(Transaction("deposit", code, amount))

    def _check_withdraw(self, code, amount):
        if self._balances[code] < amount:
            raise InsufficientFunds(code, self._balances[code], amount)

    def withdraw(self, currency, amount):
        amount = _to_amount(amount)
        code = self._code(currency)
        self._check_withdraw(code, amount)
        self._balances[code] -= amount
        self._history.append(Transaction("withdraw", code, amount))

    def balance(self, currency):
        return self._balances[self._code(currency)].quantize(_CENT)

    def transfer(self, other, currency, amount):
        amount = _to_amount(amount)
        code = self._code(currency)
        other._code(currency)
        self._check_withdraw(code, amount)
        self._balances[code] -= amount
        other._balances[code] += amount
        self._history.append(Transaction("transfer_out", code, amount))
        other._history.append(Transaction("transfer_in", code, amount))

    def convert(self, currency_from, currency_to, amount, rate):
        amount = _to_amount(amount)
        source, target = self._code(currency_from), self._code(currency_to)
        received = (amount * Decimal(str(rate))).quantize(_CENT, rounding=ROUND_HALF_EVEN)
        self._check_withdraw(source, amount)
        self._balances[source] -= amount
        self._balances[target] += received
        self._history.append(Transaction("withdraw", source, amount))
        self._history.append(Transaction("deposit", target, received))

    @property
    def history(self):
        return list(self._history)
