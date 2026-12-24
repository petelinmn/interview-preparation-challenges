"""Урок 1. Основы.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l01_basics
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l01_basics
           (PowerShell: $env:SOLUTION=1)
"""


def min_max(xs):
    """Минимум и максимум последовательности как кортеж (min, max).

    Пустая последовательность -> None. Встроенные min/max разрешены.
    """
    raise NotImplementedError


def fizzbuzz(n):
    """Для одного числа: кратно 3 и 5 -> "FizzBuzz", только 3 -> "Fizz",
    только 5 -> "Buzz", иначе само число строкой.
    """
    raise NotImplementedError


def classify(n):
    """n < 0 -> "negative", 0 -> "zero", 1..9 -> "small", иначе "large".

    Подсказка: match с охранными условиями или цепочка if/elif.
    """
    raise NotImplementedError


def div_mod(a, b):
    """Целочисленное деление как в C#: результат округляется К НУЛЮ.

    Возвращает (частное, остаток), где a == частное * b + остаток и остаток
    имеет знак делимого. div_mod(-7, 2) == (-3, -1). Деление на ноль -> None.
    Подсказка: Python делит с округлением вниз; считай по модулям и верни знак.
    """
    raise NotImplementedError


def collatz_steps(n):
    """Число шагов гипотезы Коллатца до единицы (чётное: n // 2, нечётное: 3 * n + 1).

    collatz_steps(1) == 0, collatz_steps(6) == 8. Для n <= 0 -> None.
    """
    raise NotImplementedError
