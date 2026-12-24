# Урок 2. Строки, руны, форматирование

Время: ~40 минут. Запусти `go test -v -run Example ./tutorial/02_strings`, затем решай [stub.go](stub.go).

## C# → Go

| C# | Go |
|---|---|
| `string` — UTF-16, `char` — 16 бит | `string` — **неизменяемый срез байт** в UTF-8; `byte` = байт, `rune` = кодовая точка (Unicode, `int32`) |
| `s.Length` | `len(s)` — число **байт**, не символов; символов: `utf8.RuneCountInString(s)` или `len([]rune(s))` |
| `s[i]` — символ | `s[i]` — **байт**; символы дают `for _, r := range s` |
| `StringBuilder` | `strings.Builder` |
| `string.Join(", ", xs)` | `strings.Join(xs, ", ")` |
| `s.Split(',')`, `s.Trim()` | `strings.Split(s, ",")`, `strings.TrimSpace(s)` |
| `int.Parse`, `int.TryParse` | `strconv.Atoi(s)` возвращает `(int, error)` |
| `$"name={name}"`, `string.Format` | `fmt.Sprintf("name=%s", name)` |
| `Console.WriteLine` | `fmt.Println`, `fmt.Printf` |

## Главное

**Строка — это байты.** Кириллица в UTF-8 занимает 2 байта на букву, поэтому `len("привет") == 12`. Индексация `s[0]` даёт байт, а срез `s[:3]` может разрезать букву пополам. Для посимвольной работы используй `range` (даёт руны) или конвертацию `[]rune(s)`.

**Строки неизменяемы.** Конкатенация в цикле создаёт новую строку каждый раз: для сборки используй `strings.Builder` (методы `WriteString`, `WriteByte`, `WriteRune`, затем `String()`).

**Глаголы `fmt`:** `%v` — значение по умолчанию, `%+v` — со именами полей структуры, `%#v` — как Go-литерал, `%T` — тип, `%d` — целое, `%s` — строка, `%q` — строка в кавычках, `%x` — шестнадцатеричное, `%.2f` — число с 2 знаками, `%5d` и `%-5d` — ширина. `%%` — знак процента.

**Пакеты.** `strings` (поиск, замена, разбиение), `strconv` (числа ↔ строки), `unicode` (классы символов), `unicode/utf8` (длина в рунах, декодирование).

**`Sprintf` против конкатенации.** Для логов и сообщений об ошибках — `fmt.Sprintf` / `fmt.Errorf`. Для горячих путей — `strings.Builder` или `strconv.AppendInt`.

## Упражнения

Пять мини-задач в [stub.go](stub.go). Запуск: `go test ./tutorial/02_strings`, эталон: `go test -tags solution ./tutorial/02_strings`.
