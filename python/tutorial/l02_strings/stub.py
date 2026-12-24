"""Урок 2. Строки.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l02_strings
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l02_strings
"""


def reverse(s):
    """Развернуть строку по символам: reverse("abc") == "cba". Подсказка: срез [::-1]."""
    raise NotImplementedError


def initials(name):
    """Инициалы: первые буквы слов (разделитель: любые пробелы) в верхнем регистре.

    "ivan petrovich sidorov" -> "IPS"; "  анна  мария " -> "АМ"; пусто -> "".
    """
    raise NotImplementedError


def is_palindrome(s):
    """Палиндром, если учитывать только буквы и цифры и не различать регистр.

    "A man, a plan, a canal: Panama" -> True; пустая строка -> True.
    Подсказка: str.isalnum, casefold.
    """
    raise NotImplementedError


def caesar(s, shift):
    """Шифр Цезаря для ASCII-букв со сдвигом shift (любое целое, в том числе отрицательное
    и больше 26). Регистр сохраняется, остальные символы не меняются.

    caesar("Hello, World!", 3) == "Khoor, Zruog!"; caesar("abc", -1) == "zab".
    Подсказка: ord/chr и оператор % (он в Python всегда неотрицательный для положительного модуля).
    """
    raise NotImplementedError


def parse_kv(s):
    """Разобрать "a=1;b=2; c = 3" в список пар [("a", "1"), ("b", "2"), ("c", "3")].

    Пробелы вокруг ключа и значения обрезаются. Части без "=" и пустые части пропускаются.
    Значение может быть пустым ("x=" -> ("x", "")). Разделяется по ПЕРВОМУ "=".
    """
    raise NotImplementedError


def wrap(text, width):
    """Жадный перенос по словам: вернуть список строк длиной не больше width.

    Слова разделены любыми пробелами; слово длиннее width занимает отдельную строку
    целиком (не разрезается). Пустой текст -> []. wrap("aaa bb c", 5) == ["aaa", "bb c"].
    """
    raise NotImplementedError
