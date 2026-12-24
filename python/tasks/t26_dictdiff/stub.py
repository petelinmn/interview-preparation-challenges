"""
Задача 26: глубокое слияние и сравнение словарей

Контекст. Конфигурации приходят слоями (по умолчанию, окружение, пользователь).
Нужно сливать их и показывать, что изменилось.

Требования:
  1. deep_merge(base, override) -> dict: возвращает НОВЫЙ словарь; вложенные
     словари сливаются рекурсивно, остальные значения (в т.ч. списки)
     заменяются значением из override. Значение None в override УДАЛЯЕТ ключ.
     Исходные словари и их вложенные объекты не изменяются и не разделяются с
     результатом (глубокая копия значений).
  2. diff(old, new) -> dict с ключами "added", "removed", "changed":
       added   — {путь: значение} для ключей, которых не было;
       removed — {путь: значение} для ключей, которые исчезли;
       changed — {путь: (старое, новое)};
     путь — строка через точку "db.host". Вложенные словари сравниваются
     рекурсивно; если тип значения изменился с dict на не-dict (или наоборот),
     это "changed" на уровне ключа. Списки сравниваются целиком.
  3. get_path(d, "a.b.c", default=None) и set_path(d, "a.b.c", value) — доступ по
     пути; set_path создаёт недостающие словари и меняет d на месте; если по
     пути лежит не-словарь — TypeError.
  4. apply_diff(old, d) -> dict: применяет результат diff() к old и возвращает
     новый словарь; apply_diff(old, diff(old, new)) == new.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Как сливать списки: заменять, склеивать?
    Нужны ли циклические ссылки? Совпадают ли ключи с точкой в имени?)
  - Почему нужна глубокая копия (copy.deepcopy) и что будет без неё?
  - Как отличить «ключа нет» от «значение None» (sentinel)?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t26

Подсказки:
  1. Внутренняя рекурсивная функция walk(old, new, prefix, out).
  2. Для apply_diff удобнее сначала set_path для added/changed, затем удалить removed.
"""


def deep_merge(base, override):
    raise NotImplementedError


def diff(old, new):
    raise NotImplementedError


def get_path(d, path, default=None):
    raise NotImplementedError


def set_path(d, path, value):
    raise NotImplementedError


def apply_diff(old, d):
    raise NotImplementedError
