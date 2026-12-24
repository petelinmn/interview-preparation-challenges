"""
РЕШЕНИЕ задачи 28. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: язык и локаль, деньги, запятые и «and» (британский
вариант), большие числа (short/long scale).

Разбор.
  - Римские цифры: жадный проход по таблице пар (1000 M, 900 CM, 500 D, ...,
    1 I), включая вычитающие пары 900/400/90/40/9/4 — так результат каноничен.
  - Разбор римских цифр: проще всего посчитать значение и сверить
    to_roman(значение) == входная строка; это отсекает IIII, IC, VX и т. п. без
    сложной грамматики.
  - Числа прописью: разбиваем по группам по три цифры справа налево; внутри
    группы — сотни, десятки (до 19 особые слова), единицы; к группе
    добавляем «thousand/million/billion».
  - bool — подкласс int, поэтому True нужно отсекать явно.
  - Порядковые: суффикс определяется последними двумя цифрами: 11, 12, 13
    всегда «th», иначе по последней цифре.

Что спрашивают дальше: тесты на всех числах диапазона (свойство: round trip),
как расширить на другой язык, «сумма прописью» для документов.
"""

_ROMAN = [(1000, "M"), (900, "CM"), (500, "D"), (400, "CD"), (100, "C"), (90, "XC"),
          (50, "L"), (40, "XL"), (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")]
_VALUES = {"I": 1, "V": 5, "X": 10, "L": 50, "C": 100, "D": 500, "M": 1000}

_SMALL = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten",
          "eleven", "twelve", "thirteen", "fourteen", "fifteen", "sixteen", "seventeen",
          "eighteen", "nineteen"]
_TENS = ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"]
_SCALES = ["", "thousand", "million", "billion"]


def to_roman(n):
    if not isinstance(n, int) or isinstance(n, bool) or not 1 <= n <= 3999:
        raise ValueError("n must be an integer in 1..3999")
    parts = []
    for value, symbol in _ROMAN:
        count, n = divmod(n, value)
        parts.append(symbol * count)
    return "".join(parts)


def from_roman(text):
    if not text or any(ch not in _VALUES for ch in text):
        raise ValueError(f"invalid roman numeral: {text!r}")
    total = 0
    for i, ch in enumerate(text):
        value = _VALUES[ch]
        if i + 1 < len(text) and _VALUES[text[i + 1]] > value:
            total -= value
        else:
            total += value
    if not 1 <= total <= 3999 or to_roman(total) != text:
        raise ValueError(f"non-canonical roman numeral: {text!r}")
    return total


def _below_thousand(n):
    words = []
    hundreds, rest = divmod(n, 100)
    if hundreds:
        words.append(f"{_SMALL[hundreds]} hundred")
    if rest:
        if rest < 20:
            words.append(_SMALL[rest])
        else:
            tens, ones = divmod(rest, 10)
            words.append(_TENS[tens] + (f"-{_SMALL[ones]}" if ones else ""))
    return " ".join(words)


def to_words(n):
    if not isinstance(n, int) or isinstance(n, bool):
        raise TypeError("n must be an int")
    if abs(n) > 999_999_999_999:
        raise ValueError("number is too large")
    if n == 0:
        return "zero"
    sign = "minus " if n < 0 else ""
    n = abs(n)
    groups = []
    index = 0
    while n:
        n, chunk = divmod(n, 1000)
        if chunk:
            text = _below_thousand(chunk)
            groups.append(f"{text} {_SCALES[index]}".strip())
        index += 1
    return sign + " ".join(reversed(groups))


def ordinal(n):
    if n < 0:
        raise ValueError("n must be >= 0")
    if 10 <= n % 100 <= 20:
        suffix = "th"
    else:
        suffix = {1: "st", 2: "nd", 3: "rd"}.get(n % 10, "th")
    return f"{n}{suffix}"
