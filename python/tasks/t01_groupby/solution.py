"""
РЕШЕНИЕ задачи 1. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру:
  - Размер: для потока слов считают «на лету», не храня весь список.
  - lower() или casefold()? Для немецкого «ß» casefold корректнее.

Разбор.
  - Ключ группы — отсортированные буквы слова: у анаграмм он совпадает.
    Ключ должен быть хэшируемым, поэтому строка, а не список.
  - dict в Python помнит порядок вставки, поэтому группы выходят в порядке
    первого появления без дополнительных усилий. defaultdict(list) убирает
    проверку «ключ уже есть».
  - Слова выделяются регулярным выражением [^\\W_]+ — «не-не-буква» без
    подчёркивания (\\w включает '_'). Это работает с кириллицей, потому что
    у str-паттернов Юникод включён по умолчанию.
  - Counter.most_common сортирует только по счётчику и при равенстве оставляет
    порядок вставки, а нужен тай-брейк по слову: поэтому sorted с ключом
    (-count, word). Для больших данных и малого n лучше heapq.nsmallest.

Что обычно спрашивают дальше:
  - Сложность? n слов длины k: O(n * k log k).
  - Как сделать это потоково или параллельно (merge Counter-ов)?
"""
import re
from collections import Counter, defaultdict

_WORD = re.compile(r"[^\W_]+")


def group_anagrams(words: list[str]) -> list[list[str]]:
    groups: dict[str, list[str]] = defaultdict(list)
    for word in words:
        groups["".join(sorted(word.lower()))].append(word)
    return list(groups.values())


def top_words(text: str, n: int) -> list[tuple[str, int]]:
    if n <= 0:
        return []
    counts = Counter(w.lower() for w in _WORD.findall(text))
    return sorted(counts.items(), key=lambda item: (-item[1], item[0]))[:n]
