"""Решение урока 13.

Разбор:
  * read_lines: splitlines() корректно работает с пустым файлом и последней строкой без \\n.
  * count_words: итерация по файлу построчно (память O(строка)).
  * write_csv / read_csv: DictWriter(extrasaction="ignore", restval="") реализует правила про лишние
    и отсутствующие ключи; newline="" обязателен.
  * save_json: запись во временный файл рядом + os.replace (атомарно, в той же файловой системе).
    Сериализуем в строку ДО открытия файла: при TypeError ничего не создаётся и цель не тронута.
  * load_json: FileNotFoundError -> default; JSONDecodeError наследует ValueError.
  * find_files: rglob("*") + is_file + фильтр по суффиксу; relative_to + as_posix, затем sorted.
  * parse_env_file: partition даёт ключ/значение; кавычки снимаем, если они парные.
"""
import csv
import json
import os
from pathlib import Path


def read_lines(path):
    return Path(path).read_text(encoding="utf-8").splitlines()


def count_words(path):
    total = 0
    with open(path, encoding="utf-8") as f:
        for line in f:
            total += len(line.split())
    return total


def write_csv(path, rows, fields):
    with open(path, "w", encoding="utf-8", newline="") as f:
        writer = csv.DictWriter(f, fieldnames=fields, extrasaction="ignore", restval="")
        writer.writeheader()
        writer.writerows(rows)


def read_csv(path):
    with open(path, encoding="utf-8", newline="") as f:
        return list(csv.DictReader(f))


def save_json(path, obj):
    text = json.dumps(obj, indent=2, ensure_ascii=False, sort_keys=True)
    path = Path(path)
    tmp = path.with_name(path.name + ".tmp")
    try:
        tmp.write_text(text, encoding="utf-8")
        os.replace(tmp, path)
    finally:
        if tmp.exists():
            tmp.unlink()


def load_json(path, default=None):
    try:
        text = Path(path).read_text(encoding="utf-8")
    except FileNotFoundError:
        return default
    return json.loads(text)


def find_files(root, suffix):
    root = Path(root)
    return sorted(p.relative_to(root).as_posix() for p in root.rglob("*") if p.is_file() and p.name.endswith(suffix))


def parse_env_file(path):
    result = {}
    with open(path, encoding="utf-8") as f:
        for number, raw in enumerate(f, start=1):
            line = raw.strip()
            if not line or line.startswith("#"):
                continue
            key, sep, value = line.partition("=")
            if not sep:
                raise ValueError(f"line {number}: expected KEY=VALUE")
            value = value.strip()
            if len(value) >= 2 and value[0] == value[-1] and value[0] in "'\"":
                value = value[1:-1]
            result[key.strip()] = value
    return result
