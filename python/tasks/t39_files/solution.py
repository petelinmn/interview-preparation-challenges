"""
РЕШЕНИЕ задачи 39. Не подглядывай, пока не попробуешь сам :)

Вопросы интервьюеру: размер дерева, жёсткие ссылки, нужна ли побайтовая
проверка после хэша, права доступа.

Разбор.
  - Дубликаты ищем в три прохода: группировка по размеру (бесплатно из
    stat), затем хэш только внутри групп с ≥2 файлами. Файлы уникального
    размера не читаются вообще — на практике это отсекает почти всё.
  - Хэш считаем потоком: блоки по 64 КБ, память O(1) независимо от размера файла.
  - Симлинки пропускаем: иначе возможны циклы и двойной счёт.
  - safe_join защищает от path traversal: после resolve() результат должен
    лежать внутри resolve() базового каталога. Абсолютная часть в
    Path.joinpath ПЕРЕЗАПИСЫВАЕТ путь целиком — поэтому проверка ПОСЛЕ
    объединения, а не фильтрация строк.
  - human_size использует степени 1024 и одну цифру после точки; для байт —
    целое число.
  - tree: сортировка (не файл, имя.lower()) даёт каталоги первыми; глубину
    ограничиваем параметром, рекурсия — по max_depth.
  - В тестах используем TemporaryDirectory: тест не должен трогать реальный
    диск и оставлять мусор.

Что спрашивают дальше: os.scandir против Path.iterdir по скорости, watchdog,
параллельное хэширование, content-addressable storage.
"""
import hashlib
from collections import defaultdict
from pathlib import Path


def file_hash(path, algo="sha256", chunk_size=65536):
    digest = hashlib.new(algo)
    with open(path, "rb") as stream:
        for block in iter(lambda: stream.read(chunk_size), b""):
            digest.update(block)
    return digest.hexdigest()


def _files(root):
    for path in Path(root).rglob("*"):
        if path.is_symlink():
            continue
        try:
            if path.is_file():
                yield path
        except OSError:
            continue


def find_duplicates(root):
    by_size = defaultdict(list)
    for path in _files(root):
        try:
            by_size[path.stat().st_size].append(path)
        except OSError:
            continue
    groups = []
    for size, paths in by_size.items():
        if len(paths) < 2:
            continue
        by_hash = defaultdict(list)
        for path in paths:
            try:
                by_hash[file_hash(path)].append(path)
            except OSError:
                continue
        groups.extend(sorted(group) for group in by_hash.values() if len(group) >= 2)
    return sorted(groups, key=lambda g: g[0])


def dir_size(root):
    total = 0
    for path in _files(root):
        try:
            total += path.stat().st_size
        except OSError:
            continue
    return total


def human_size(n):
    if n < 0:
        raise ValueError("size must be >= 0")
    if n < 1024:
        return f"{n} B"
    value = float(n)
    for unit in ("KB", "MB", "GB", "TB"):
        value /= 1024
        if value < 1024 or unit == "TB":
            return f"{value:.1f} {unit}"


def safe_join(base, *parts):
    base_resolved = Path(base).resolve()
    candidate = base_resolved.joinpath(*parts).resolve()
    if not candidate.is_relative_to(base_resolved):
        raise ValueError(f"path escapes the base directory: {candidate}")
    return candidate


def tree(root, max_depth=None):
    lines = []

    def walk(directory, depth):
        if max_depth is not None and depth > max_depth:
            return
        entries = sorted(directory.iterdir(), key=lambda p: (not p.is_dir(), p.name.lower()))
        for entry in entries:
            if entry.is_dir() and not entry.is_symlink():
                lines.append("  " * (depth - 1) + entry.name + "/")
                walk(entry, depth + 1)
            else:
                lines.append("  " * (depth - 1) + entry.name)

    walk(Path(root), 1)
    return lines
