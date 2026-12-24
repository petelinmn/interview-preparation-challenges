# Урок 18. JSON: encoding/json

Время: ~40 минут. `go test -v -run Example ./tutorial/18_json`, затем [stub.go](stub.go); типы в [types.go](types.go).

## C# → Go

| C# (System.Text.Json / Newtonsoft) | Go |
|---|---|
| `JsonSerializer.Serialize(obj)` | `json.Marshal(v)` → `([]byte, error)` |
| `JsonSerializer.Deserialize<T>(s)` | `json.Unmarshal(data, &v)` (передай **указатель**) |
| `[JsonPropertyName("id")]` | тег поля: `` `json:"id"` `` |
| `[JsonIgnore]` | `` `json:"-"` `` |
| `DefaultIgnoreCondition.WhenWritingNull` | `omitempty` в теге |
| `JsonConverter<T>` | методы `MarshalJSON() ([]byte, error)` и `UnmarshalJSON([]byte) error` |
| `Dictionary<string,object>` / `JsonNode` | `map[string]any`; числа становятся `float64` |
| `Utf8JsonReader` / потоковая работа | `json.NewDecoder(r)` / `json.NewEncoder(w)` |
| `JsonSerializerOptions.UnmappedMemberHandling = Disallow` | `dec.DisallowUnknownFields()` |

## Главное

**Только экспортируемые поля** (с большой буквы) попадают в JSON; имя по умолчанию совпадает с именем поля, обычно его переименовывают тегом в `snake_case`/`camelCase`.

**Теги:** `json:"name"` — имя; `json:"name,omitempty"` — не выводить нулевое значение (`0`, `""`, `false`, `nil`, пустой срез и карту); `json:"-"` — игнорировать; `json:",string"` — число как строка.

**`nil`-срез → `null`, пустой срез → `[]`.** Если клиент ждёт массив, инициализируй `[]T{}`.

**Разбор в `any`** даёт `map[string]any`, `[]any`, `string`, `bool`, `nil` и **`float64`** для любых чисел (большие целые теряют точность; для точности — `json.Number` через `dec.UseNumber()` или типизированная структура). Предпочитай разбор в структуры.

**Неизвестные поля** по умолчанию молча игнорируются. Для строгих API включай `DisallowUnknownFields`. Лишние данные после значения `Unmarshal` отвергает, а `Decoder` — нет (он читает поток значений): проверяй конец ввода.

**Ошибки разбора:** `*json.SyntaxError` (битый JSON), `*json.UnmarshalTypeError` (например, строка вместо числа; есть поля `Field`, `Value`, `Offset`). Проверяй их через `errors.As`.

**Свои форматы.** Реализуй `MarshalJSON`/`UnmarshalJSON` (или `encoding.TextMarshaler`). Для `UnmarshalJSON` получатель — указатель; значение `null` по соглашению должно быть no-op. `time.Time` уже умеет RFC 3339.

**Потоки.** `json.NewDecoder(r.Body).Decode(&v)` для HTTP; `json.NewEncoder(w).Encode(v)` пишет значение и перевод строки; `SetIndent` включает отступы.

## Упражнения

Типы в [types.go](types.go). Пять функций и методы в [stub.go](stub.go). Запуск: `go test ./tutorial/18_json`.
