# Урок 13. Файлы, `pathlib`, JSON, CSV

Время: ~45 минут. Примеры: [test_demo.py](test_demo.py) (`-k l13_files.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| `File.ReadAllText(path)` | `Path(path).read_text(encoding="utf-8")` |
| `File.WriteAllText(path, s)` | `Path(path).write_text(s, encoding="utf-8")` |
| `File.ReadAllLines`, `StreamReader.ReadLine` | `for line in f:` (лениво) или `path.read_text().splitlines()` |
| `using var f = File.OpenRead(...)` | `with open(path, "rb") as f:` |
| `Path.Combine(a, b)` | `Path(a) / b` |
| `Path.GetFileName`, `GetExtension` | `p.name`, `p.suffix`, `p.stem`, `p.parent` |
| `Directory.GetFiles(dir, "*.txt")`, `EnumerateFiles` | `dir.glob("*.txt")`, `dir.rglob("*.txt")`, `dir.iterdir()` |
| `File.Exists`, `Directory.CreateDirectory` | `p.exists()`, `p.is_file()`, `p.mkdir(parents=True, exist_ok=True)` |
| `Path.GetTempPath` | `tempfile.gettempdir()`, `tempfile.TemporaryDirectory()` |
| `System.Text.Json.JsonSerializer` | `json.dumps(obj)`, `json.loads(s)`, `json.dump(obj, f)`, `json.load(f)` |
| CsvHelper | `csv.DictReader`, `csv.DictWriter`, `csv.reader`, `csv.writer` |
| `Environment.GetEnvironmentVariable` | `os.environ.get("NAME", "default")` |
| `FileNotFoundException`, `IOException` | `FileNotFoundError`, `PermissionError` (оба — `OSError`) |

## Главное

**Всегда указывай `encoding="utf-8"`** при `open`/`read_text`: иначе кодировка зависит от платформы (в Windows это `cp1251`/`cp1252`), и тот же код ведёт себя по-разному.

**Режимы `open`.** `"r"` (текст, по умолчанию), `"w"` (перезапись, **обнуляет файл!**), `"a"` (дописывание), `"x"` (только создание), `"rb"`/`"wb"` (байты), `"r+"`. Читай построчно (`for line in f`), если файл велик; строки содержат `\n`, убирай `rstrip("\n")`.

**`pathlib.Path`** заменяет `os.path`: операторы `/`, методы `read_text`, `write_text`, `glob`, `exists`, `unlink`, `rename`, `stat().st_size`. Переносимо между Windows и Linux. В строку: `str(p)`, в posix-вид: `p.as_posix()`.

**JSON.** Соответствие типов: `dict` ↔ object, `list`/`tuple` → array, `str`, `int`/`float`, `True` ↔ `true`, `None` ↔ `null`. `json.dumps(obj, indent=2, ensure_ascii=False, sort_keys=True)`. Кортеж туда-обратно становится списком, ключи словаря — строками (`{1: "a"}` вернётся как `{"1": "a"}`). Свои типы: `default=` при записи (`default=str` или функция), `object_hook` при чтении. Ошибка формата — `json.JSONDecodeError` (подкласс `ValueError`).

**CSV.** Открывай файл с `newline=""` (иначе в Windows появятся пустые строки). `DictReader` даёт словари со строковыми значениями (приводи типы сам), `DictWriter(f, fieldnames=[...])` + `writeheader()`.

**Атомарная запись.** Чтобы читатель никогда не увидел полупустой файл: записать во временный файл **в той же папке** и `os.replace(tmp, target)` (атомарная замена).

**Временные файлы в тестах.** `tempfile.TemporaryDirectory()` как менеджер контекста; `unittest` умеет `addCleanup`.

**`with` обязателен.** Он закрывает файл даже при исключении.

## Упражнения

В [stub.py](stub.py): `read_lines`, `count_words`, `write_csv`/`read_csv`, `save_json`/`load_json` (атомарно), `find_files`, `parse_env_file`. Тесты создают временные папки сами. Эталон: `SOLUTION=1 ... -k l13_files`.
