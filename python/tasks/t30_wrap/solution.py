"""
РЕШЕНИЕ задачи 30. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: ширина символов (CJK, эмодзи), переносы по слогам,
оптимальный перенос (Knuth–Plass), табуляции.

Разбор.
  - Жадный алгоритм: добавляем слово, пока строка помещается. Просто и за O(n),
    но может давать «рваные» строки (оптимальный перенос — динамика).
  - Слово длиннее строки режем на куски, иначе цикл не завершится.
  - justify: пробелов нужно width - сумма длин слов; промежутков len(words)-1.
    divmod(spaces, gaps) даёт базовую ширину и остаток, который по одному
    раздаём первым промежуткам — стандартное выравнивание.
  - Единственное слово в строке нельзя растянуть: добиваем пробелами справа.
  - Последняя строка абзаца не растягивается — иначе короткий хвост выглядит
    уродливо.
  - Для кириллицы len() считает символы корректно; для CJK ширина в колонках
    терминала другая (unicodedata.east_asian_width).

Что спрашивают дальше: textwrap из стандартной библиотеки, markdown-парсер,
подсчёт ширины в терминале (wcwidth).
"""


def _chunks(word, width):
    return [word[i:i + width] for i in range(0, len(word), width)]


def wrap(text, width):
    if width < 1:
        raise ValueError("width must be >= 1")
    lines = []
    current = ""
    for word in text.split():
        for piece in _chunks(word, width) if len(word) > width else [word]:
            if not current:
                current = piece
            elif len(current) + 1 + len(piece) <= width:
                current += " " + piece
            else:
                lines.append(current)
                current = piece
    if current:
        lines.append(current)
    return lines


def _justify_line(line, width):
    words = line.split(" ")
    if len(words) == 1:
        return line.ljust(width)
    spaces = width - sum(len(w) for w in words)
    base, extra = divmod(spaces, len(words) - 1)
    parts = []
    for i, word in enumerate(words[:-1]):
        parts.append(word)
        parts.append(" " * (base + (1 if i < extra else 0)))
    parts.append(words[-1])
    return "".join(parts)


def justify(text, width):
    lines = wrap(text, width)
    return [_justify_line(line, width) for line in lines[:-1]] + lines[-1:]


def center(lines, width):
    result = []
    for line in lines:
        left = max(0, (width - len(line)) // 2)
        result.append((" " * left + line).ljust(width))
    return result


def truncate_words(text, width, suffix="..."):
    if width < len(suffix):
        raise ValueError("width is smaller than the suffix")
    normalized = " ".join(text.split())
    if len(normalized) <= width:
        return normalized
    room = width - len(suffix)
    cut = normalized[:room + 1]
    if " " in cut:
        head = cut.rsplit(" ", 1)[0]
        if len(normalized) > room and normalized[room] == " ":
            head = normalized[:room]
        return head.rstrip() + suffix
    return normalized[:room] + suffix
