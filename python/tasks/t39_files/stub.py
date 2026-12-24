"""
Задача 39: файловая система — pathlib, хэши, дубликаты

Контекст. Утилита наводит порядок в каталоге: находит дубликаты, считает
размеры и безопасно работает с путями.

Требования (все функции принимают pathlib.Path или str):
  1. file_hash(path, algo="sha256", chunk_size=65536) -> str: шестнадцатеричный
     хэш; файл читается ПОТОКОМ блоками (нельзя читать весь файл в память).
  2. find_duplicates(root) -> list[list[Path]]: группы файлов с одинаковым
     содержимым (минимум 2 файла в группе), рекурсивно. Алгоритм обязан сначала
     группировать по РАЗМЕРУ и хэшировать только файлы с одинаковым размером.
     Внутри группы пути отсортированы; группы отсортированы по первому пути.
     Симлинки игнорируются; пустые файлы (размер 0) считаются дубликатами друг
     друга. Недоступные файлы (PermissionError) пропускаются.
  3. dir_size(root) -> int: суммарный размер файлов рекурсивно (без симлинков).
  4. human_size(n) -> str: 0 -> "0 B", 1023 -> "1023 B", 1024 -> "1.0 KB",
     1536 -> "1.5 KB", 1048576 -> "1.0 MB", и далее GB, TB. Отрицательное ->
     ValueError.
  5. safe_join(base, *parts) -> Path: объединяет пути и гарантирует, что
     результат остаётся ВНУТРИ base (защита от "../../etc/passwd" и
     абсолютных частей); иначе ValueError. Символические ссылки раскрываются
     (resolve), существование файла не требуется.
  6. tree(root, max_depth=None) -> list[str]: строки с отступом в два пробела
     за уровень, каталоги с "/" на конце, сортировка: сначала каталоги, потом
     файлы, внутри — по имени (без учёта регистра). Корень не выводится.

Подумай, прежде чем писать:
  - Какие вопросы задать интервьюеру? (Огромные деревья — os.scandir/walk?
    Хэш-коллизии — сверять побайтово? Жёсткие ссылки?)
  - Почему «сначала размер, потом хэш» ускоряет поиск дубликатов на порядки?
  - Чем pathlib удобнее os.path? Path traversal: как он происходит?
  - Что такое tempfile.TemporaryDirectory и зачем он в тестах?

Проверка:  py -3.13 -m unittest discover -t . -s tasks -k t39

Подсказки:
  1. hashlib.new(algo); iter(lambda: f.read(chunk), b"").
  2. Path.rglob("*"), is_file(), is_symlink(), stat().st_size.
  3. resolved.is_relative_to(base.resolve()).
"""
from pathlib import Path  # noqa: F401


def file_hash(path, algo="sha256", chunk_size=65536):
    raise NotImplementedError


def find_duplicates(root):
    raise NotImplementedError


def dir_size(root):
    raise NotImplementedError


def human_size(n):
    raise NotImplementedError


def safe_join(base, *parts):
    raise NotImplementedError


def tree(root, max_depth=None):
    raise NotImplementedError
