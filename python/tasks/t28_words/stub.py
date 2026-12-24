"""
Задача 28: числа прописью и римские цифры

Контекст. Генерация чеков и документов: число нужно напечатать словами, а
римские цифры встречаются в нумерации.

Требования:
  1. to_roman(n) -> str для 1..3999 (иначе ValueError): 4 -> "IV", 1994 ->
     "MCMXCIV". from_roman(text) -> int: понимает только КАНОНИЧЕСКИЕ записи
     ("IIII", "IC", "VX", "" и строчные — ValueError); from_roman(to_roman(n)) == n
     для всех n.
  2. to_words(n) -> str, английскими словами, для 0..999_999_999_999 (до
     триллиона), отрицательные — "minus ...": 0 -> "zero", 21 -> "twenty-one",
     100 -> "one hundred", 1234 -> "one thousand two hundred thirty-four",
     1_000_000 -> "one million", 105 -> "one hundred five". Без "and".
     Больше предела -> ValueError. Тип не int (в том числе bool, float) -> TypeError.
  3. ordinal(n) -> str: 1 -> "1st", 2 -> "2nd", 3 -> "3rd", 4 -> "4th",
     11 -> "11th", 12 -> "12th", 13 -> "13th", 21 -> "21st", 101 -> "101st",
     111 -> "111th". Для n < 0 — ValueError.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Локализация? Для денег — рубли и копейки?)
  - Жадный алгоритм для римских цифр: таблица (значение, символ) по убыванию.
  - Как проверить каноничность при разборе (обратное преобразование и сравнение)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t28

Подсказки:
  1. divmod(n, 1000) в цикле по группам [("", 1), ("thousand", 1000), ...].
  2. from_roman: разбери жадно, затем проверь to_roman(result) == text.
"""


def to_roman(n):
    raise NotImplementedError


def from_roman(text):
    raise NotImplementedError


def to_words(n):
    raise NotImplementedError


def ordinal(n):
    raise NotImplementedError
