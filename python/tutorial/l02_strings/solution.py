"""Решение урока 2.

Разбор:
  * reverse: срез с отрицательным шагом; работает по символам Unicode.
  * initials: split() без аргумента сам отбрасывает пустые части и лишние пробелы.
  * is_palindrome: нормализуем в список символов и сравниваем с его разворотом.
  * caesar: ord/chr + %; Python-овский % для отрицательных чисел даёт неотрицательный
    результат, поэтому сдвиг -1 работает без особых случаев.
  * parse_kv: partition возвращает ("до", "=", "после") и показывает, был ли разделитель.
  * wrap: накапливаем текущую строку; если слово не влезает, закрываем строку.
"""


def reverse(s):
    return s[::-1]


def initials(name):
    return "".join(word[0].upper() for word in name.split())


def is_palindrome(s):
    chars = [c.casefold() for c in s if c.isalnum()]
    return chars == chars[::-1]


def caesar(s, shift):
    out = []
    for c in s:
        if "a" <= c <= "z":
            out.append(chr((ord(c) - ord("a") + shift) % 26 + ord("a")))
        elif "A" <= c <= "Z":
            out.append(chr((ord(c) - ord("A") + shift) % 26 + ord("A")))
        else:
            out.append(c)
    return "".join(out)


def parse_kv(s):
    result = []
    for part in s.split(";"):
        key, sep, value = part.partition("=")
        if sep:
            result.append((key.strip(), value.strip()))
    return result


def wrap(text, width):
    lines = []
    current = ""
    for word in text.split():
        if not current:
            current = word
        elif len(current) + 1 + len(word) <= width:
            current += " " + word
        else:
            lines.append(current)
            current = word
    if current:
        lines.append(current)
    return lines
