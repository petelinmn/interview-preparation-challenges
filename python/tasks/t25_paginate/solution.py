"""
РЕШЕНИЕ задачи 25. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: данные меняются во время обхода, сортировка по
неуникальному полю, нужен ли total (дорогой COUNT).

Разбор.
  - Offset/limit прост, но в SQL OFFSET N читает и выбрасывает N строк, а при
    вставках в начало элементы «съезжают»: один элемент приходит на двух
    страницах или теряется. Курсор (keyset) использует условие id > after и
    индекс — стабилен и быстр.
  - Для неуникального ключа сортировки курсор составной: (значение, id).
  - Курсор делают непрозрачным (base64 от JSON), чтобы клиент не зависел от
    внутреннего формата и его можно было менять. Подпись (HMAC) защищает от
    подделки.
  - Страница — срез [ (page-1)*per_page : page*per_page ]; число страниц —
    потолочное деление.
  - iter_pages — генератор: ленивая выгрузка без загрузки всего в память.
  - Padding base64 восстанавливаем при декодировании: len % 4.

Что спрашивают дальше: GraphQL connections, двунаправленные курсоры, подпись курсора.
"""
import base64
import binascii
import json


def paginate(items, page, per_page):
    if page < 1 or per_page < 1:
        raise ValueError("page and per_page must be >= 1")
    total = len(items)
    start = (page - 1) * per_page
    return {
        "items": list(items[start:start + per_page]),
        "page": page,
        "per_page": per_page,
        "total": total,
        "pages": -(-total // per_page),
        "has_next": start + per_page < total,
        "has_prev": page > 1,
    }


def cursor_page(items, limit, after=None):
    if limit < 1:
        raise ValueError("limit must be >= 1")
    rest = [item for item in items if after is None or item["id"] > after]
    chunk = rest[:limit]
    more = len(rest) > limit
    return {"items": chunk, "next_cursor": chunk[-1]["id"] if more else None}


def encode_cursor(value):
    raw = json.dumps(value, separators=(",", ":")).encode()
    return base64.urlsafe_b64encode(raw).decode().rstrip("=")


def decode_cursor(text):
    try:
        padded = text + "=" * (-len(text) % 4)
        return json.loads(base64.urlsafe_b64decode(padded.encode()))
    except (ValueError, binascii.Error, UnicodeDecodeError, AttributeError) as error:
        raise ValueError("invalid cursor") from error


def iter_pages(fetch, limit):
    after = None
    while True:
        page = fetch(after, limit)
        yield from page["items"]
        after = page["next_cursor"]
        if after is None:
            return
