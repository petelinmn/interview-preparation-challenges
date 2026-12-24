# Урок 15. Дата и время, регулярные выражения

Время: ~45 минут. Примеры: [test_demo.py](test_demo.py) (`-k l15_datetime_regex.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| `DateTime.Now`, `DateTime.UtcNow` | `datetime.now()`, `datetime.now(timezone.utc)` |
| `DateOnly`, `TimeOnly` | `datetime.date`, `datetime.time` |
| `DateTime` (дата + время) | `datetime.datetime` |
| `TimeSpan` | `datetime.timedelta(days=1, hours=2)`, разность дат даёт `timedelta` |
| `dt.AddDays(1)` | `dt + timedelta(days=1)` |
| `DateTime.Parse(s)`, `ParseExact` | `datetime.fromisoformat(s)`, `datetime.strptime(s, "%Y-%m-%d")` |
| `dt.ToString("yyyy-MM-dd HH:mm")` | `dt.strftime("%Y-%m-%d %H:%M")`, `dt.isoformat()` |
| `DateTimeOffset`, `TimeZoneInfo` | **осведомлённый** `datetime` с `tzinfo`: `timezone.utc`, `timezone(timedelta(hours=3))`, `zoneinfo.ZoneInfo("Europe/Moscow")` |
| `DayOfWeek` | `d.weekday()` (понедельник = 0), `d.isoweekday()` (понедельник = 1) |
| `Regex.IsMatch`, `Match`, `Matches`, `Replace` | `re.search`, `re.match`, `re.fullmatch`, `re.findall`, `re.finditer`, `re.sub` |
| именованные группы `(?<name>...)` | `(?P<name>...)` и `m.group("name")` / `m.groupdict()` |
| `RegexOptions.IgnoreCase` | `re.IGNORECASE` (или флаг `(?i)`) |
| `@"\d+"` (verbatim) | `r"\d+"` — сырая строка |

## Главное

**Наивные и осведомлённые datetime.** Объект без `tzinfo` — «наивный» («какое-то локальное время»); с `tzinfo` — осведомлённый. Их **нельзя сравнивать и вычитать** друг с другом (`TypeError`). Правило: храни и передавай время в UTC (`datetime.now(timezone.utc)`), в местное переводи только для показа (`dt.astimezone(tz)`). Для пояса по имени нужен `zoneinfo` (на Windows ещё пакет `tzdata`).

**Строгий разбор.** `date.fromisoformat` в 3.11+ принимает несколько форматов (`"20240501"`, `"2024-W01-1"`): для жёсткого формата сначала проверь регулярным выражением. `strptime` с форматом строгий, но медленный.

**Арифметика.** `d2 - d1` даёт `timedelta`; `.days`, `.total_seconds()`. Месяцы и годы в `timedelta` не входят (нет «+1 месяц»): используй `calendar.monthrange`, `dateutil.relativedelta` (внешний) или считай вручную. `date.replace(day=...)` меняет поле. Високосный год: `calendar.isleap(y)`.

**Форматы.** `%Y-%m-%d %H:%M:%S`, `%d.%m.%Y`, `%a %b`, `%f` (микросекунды), `%z` (смещение). Имена месяцев зависят от локали.

**Тестируемость.** Не вызывай `datetime.now()` глубоко внутри логики: передавай «сейчас» параметром (`today`), тогда тесты детерминированы. `unittest.mock.patch` — крайняя мера.

**Регулярные выражения.**
* `re.search(p, s)` ищет в любом месте; `re.match` — только с начала; `re.fullmatch` — вся строка. Результат — `Match` или `None` (проверяй!).
* `re.findall(p, s)` возвращает список строк (или кортежей, если групп несколько); `re.finditer` — итератор `Match`; `re.sub(p, repl, s)` — замена, `repl` может быть функцией.
* `re.compile(p)` компилирует заранее (кэш есть и без него); флаги `re.I`, `re.M`, `re.S`, `re.X` (с комментариями).
* Жадность: `.*` захватывает максимум, `.*?` — минимум. `\b` — граница слова. `^` и `$` по умолчанию про всю строку.
* Не разбирай HTML/JSON регулярками; не пиши катастрофические шаблоны вида `(a+)+`.
* Метасимволы в данных экранируй: `re.escape(user_text)`.

## Упражнения

В [stub.py](stub.py): `parse_date`, `days_between`, `age_on`, `add_workdays`, `format_duration`, `extract_emails`, `parse_log_line`, `normalize_phone`. «Сегодня» всегда передаётся параметром. Эталон: `SOLUTION=1 ... -k l15_datetime_regex`.
