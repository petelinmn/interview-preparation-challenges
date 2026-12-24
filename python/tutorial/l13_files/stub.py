"""Урок 13. Файлы, JSON, CSV.

Проверка:  py -3.13 -m unittest discover -t . -s tutorial -k l13_files
Эталон:    SOLUTION=1 py -3.13 -m unittest discover -t . -s tutorial -k l13_files
Пути приходят как str или pathlib.Path; кодировка везде UTF-8.
"""


def read_lines(path):
    """Строки файла без символа перевода строки в конце каждой: "a\\nb\\n" -> ["a", "b"].

    Пустой файл -> []. Последняя строка без "\\n" тоже возвращается. Нет файла -> FileNotFoundError.
    """
    raise NotImplementedError


def count_words(path):
    """Количество слов (разделённых пробельными символами) во всём файле. Читай построчно."""
    raise NotImplementedError


def write_csv(path, rows, fields):
    """Записать список словарей в CSV: первая строка — заголовок `fields`, дальше значения в этом же
    порядке. Лишние ключи в словарях игнорируются, отсутствующие -> пустое значение.
    Файл открывать с newline="". Перезаписывает файл.
    """
    raise NotImplementedError


def read_csv(path):
    """Прочитать CSV с заголовком в список словарей (значения — строки). Только заголовок -> []."""
    raise NotImplementedError


def save_json(path, obj):
    """Сохранить obj как JSON (UTF-8, indent=2, ensure_ascii=False, ключи отсортированы)
    АТОМАРНО: записать во временный файл рядом (имя пути + ".tmp") и os.replace на целевой.
    После вызова временного файла остаться не должно; при ошибке сериализации целевой файл
    остаётся нетронутым (и .tmp убирается).
    """
    raise NotImplementedError


def load_json(path, default=None):
    """Прочитать JSON из файла. Файла нет -> default. Файл есть, но не JSON -> ValueError
    (json.JSONDecodeError подходит, это подкласс).
    """
    raise NotImplementedError


def find_files(root, suffix):
    """Все файлы под root (рекурсивно) с расширением suffix (например ".py") — как отсортированный
    список путей ОТНОСИТЕЛЬНО root в posix-виде ("sub/c.py"). Папки не включать.
    """
    raise NotImplementedError


def parse_env_file(path):
    """Разобрать файл настроек вида KEY=VALUE в словарь.

    * пустые строки и строки, начинающиеся с "#" (после пробелов), пропускаются;
    * ключ и значение обрезаются по краям; значение может быть пустым; делить по ПЕРВОМУ "=";
    * значение в одинарных или двойных кавычках "x y" возвращается без кавычек;
    * строка без "=" -> ValueError с номером строки в тексте (нумерация с 1).
    """
    raise NotImplementedError
