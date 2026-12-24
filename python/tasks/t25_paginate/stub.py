"""
Задача 25: пагинация (offset и курсор)

Контекст. API отдаёт списки страницами. Нужно реализовать оба популярных
способа и понять, чем они отличаются.

Требования:
  1. paginate(items, page, per_page) -> dict: страница с 1. Ключи результата:
     "items" (срез), "page", "per_page", "total", "pages" (число страниц, для
     пустого списка 0), "has_next", "has_prev". Страница за пределами —
     пустой "items", has_next=False. page < 1 или per_page < 1 -> ValueError.
  2. cursor_page(items, limit, after=None) -> dict: items — список dict с
     уникальным целым "id", отсортированный по id по возрастанию. Возвращает
     {"items": до limit элементов с id > after, "next_cursor": id последнего
     элемента страницы или None, если страниц больше нет}. limit < 1 ->
     ValueError. Курсор устойчив к вставкам: новые элементы с большим id
     не сдвигают уже выданные страницы.
  3. encode_cursor(value) / decode_cursor(text): непрозрачная строка для
     клиента — base64 (urlsafe, без '=' на конце) от JSON. decode_cursor на
     мусоре -> ValueError.
  4. iter_pages(fetch, limit): генератор; fetch(after, limit) -> dict в формате
     cursor_page; отдаёт элементы по одному, пока next_cursor не None.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Размер данных? Данные меняются во время
    обхода? Сортировка по неуникальному полю — составной курсор?)
  - Почему OFFSET медленный на больших смещениях в SQL и «плывёт» при вставках?
  - Зачем курсор непрозрачный?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t25

Подсказки:
  1. math.ceil для pages или -(-total // per_page).
  2. base64.urlsafe_b64encode(...).rstrip(b"="), при декодировании вернуть padding.
"""


def paginate(items, page, per_page):
    raise NotImplementedError


def cursor_page(items, limit, after=None):
    raise NotImplementedError


def encode_cursor(value):
    raise NotImplementedError


def decode_cursor(text):
    raise NotImplementedError


def iter_pages(fetch, limit):
    raise NotImplementedError
