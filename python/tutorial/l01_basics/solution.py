"""Решение урока 1.

Разбор:
  * min_max: пустую последовательность отсекаем явно: min([]) бросает ValueError.
  * fizzbuzz: проверка на 15 (или на оба условия) идёт первой, иначе "Fizz"
    перекроет "FizzBuzz".
  * classify: match с охранными условиями читается как таблица.
  * div_mod: Python делит вниз (-7 // 2 == -4), а C# к нулю (-3). Считаем по модулям,
    знак частного отрицателен, если знаки аргументов различаются; остаток выводим
    из тождества a == q * b + r.
  * collatz_steps: целые числа в Python не переполняются, цикл безопасен.
"""


def min_max(xs):
    xs = list(xs)
    if not xs:
        return None
    return min(xs), max(xs)


def fizzbuzz(n):
    if n % 15 == 0:
        return "FizzBuzz"
    if n % 3 == 0:
        return "Fizz"
    if n % 5 == 0:
        return "Buzz"
    return str(n)


def classify(n):
    match n:
        case _ if n < 0:
            return "negative"
        case 0:
            return "zero"
        case _ if n < 10:
            return "small"
        case _:
            return "large"


def div_mod(a, b):
    if b == 0:
        return None
    q = abs(a) // abs(b)
    if (a < 0) != (b < 0):
        q = -q
    return q, a - q * b


def collatz_steps(n):
    if n <= 0:
        return None
    steps = 0
    while n != 1:
        n = n // 2 if n % 2 == 0 else 3 * n + 1
        steps += 1
    return steps
