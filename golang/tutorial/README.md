# Учебник Go для .NET-разработчика

22 коротких урока: прочитал → запустил примеры → решил мини-задания. Цель: за два дня начать писать на Go, не изучая его с нуля. Ты уже знаешь, что такое интерфейс, дженерик, поток и HTTP-контроллер; здесь разбирается только то, **как это делается в Go и что в нём иначе**.

Нужен Go 1.25 или новее (используются `testing/synctest`, `wg.Go`, `b.Loop`). Все команды выполняются из папки `golang/`.

## Как проходить урок

1. Прочитай `LESSON.md`: в начале таблица «C# → Go», потом главное и ловушки.
2. Запусти примеры: `go test -v -run Example ./tutorial/NN_тема`. Примеры лежат в `demo_test.go`, их вывод проверяется (`// Output:`). Меняй их и смотри, что получится: именно так проверяют гипотезы в Go.
3. Открой `stub.go`: там условие, сигнатуры и `panic("not implemented")`. Реализуй функции и запусти `go test ./tutorial/NN_тема`. Пока в заготовке `panic`, пакет падает на первом тесте.
4. Застрял: в комментариях заготовки есть подсказки. Сравнить с эталоном можно в `solution.go` (с разбором): `go test -tags solution ./tutorial/NN_тема`.
5. Тесты написаны так, как их пишут в Go (table-driven, подтесты): открывай `*_test.go`, чтобы учиться и этому.

Урок 0 ([00_setup.md](00_setup.md)) — окружение, модули, команды `go`. Читай первым.

## План на два дня

| Блок | Уроки | Примерно |
|---|---|---|
| **День 1. Язык** | | |
| утро | 0 окружение, 1 основы, 2 строки, 3 срезы, 4 карты | 3 ч |
| день | 5 структуры, 6 интерфейсы, 7 ошибки | 2,5 ч |
| вечер | 8 указатели, 9 функции, 10 panic/recover, 11 дженерики | 2,5 ч |
| **День 2. Практика** | | |
| утро | 12 тестирование, 13 горутины, 14 каналы, 15 sync | 3 ч |
| день | 16 context, 17 ввод-вывод, 18 JSON, 19 HTTP | 3 ч |
| вечер | 20 время, 21 итераторы, 22 мини-проект TODO | 3 ч |

Если времени мало, обязательный минимум: 1–7, 13, 14, 16, 19. Остальное можно догнать по мере необходимости.

## Уроки

| # | Урок | Темы | Упражнения |
|---|---|---|---|
| 1 | [Основы](01_basics/LESSON.md) | `:=`, нулевые значения, `iota`, несколько результатов, `switch`, `defer` | `MinMax`, `Weekday`, `FizzBuzz`, `DivMod` |
| 2 | [Строки и руны](02_strings/LESSON.md) | UTF-8, `rune`, `strings.Builder`, `fmt`, `strconv` | `Reverse`, `Initials`, `ParseKeyValues`, `Describe` |
| 3 | [Срезы](03_slices/LESSON.md) | `len`/`cap`, `append`, общий массив, пакет `slices` | `Filter`, `Chunk`, `Dedup`, `RemoveAt`, `Rotate` |
| 4 | [Карты](04_maps/LESSON.md) | comma-ok, `nil`-карта, порядок обхода, множества | `WordCount`, `Invert`, `GroupByLen`, `Merge` |
| 5 | [Структуры и методы](05_structs/LESSON.md) | получатели значение/указатель, встраивание, нулевое значение | `Stack`, `Employee`, `Account`, `Rect` |
| 6 | [Интерфейсы](06_interfaces/LESSON.md) | неявная реализация, type switch, `Stringer`, typed nil | `Shape`, `Describe(any)`, `NewShape` |
| 7 | [Ошибки](07_errors/LESSON.md) | `%w`, `errors.Is/As/Join`, свои типы | `Find`, `Validate`, `ValidateAll`, `FieldOf` |
| 8 | [Указатели](08_pointers/LESSON.md) | копирование, `range` копирует, глубокая копия | `Swap`, `DeepCopy`, `ApplyDiscount`, `FindItem` |
| 9 | [Функции и замыкания](09_functions/LESSON.md) | variadic, замыкания, функциональные опции, `defer` | `Counter`, `Compose`, `NewServer`, `Memoize` |
| 10 | [panic и recover](10_panic/LESSON.md) | `recover`, очистка, `Must` | `Safe`, `RunAll`, `CloseAll` |
| 11 | [Дженерики](11_generics/LESSON.md) | параметры типа, `cmp.Ordered`, `Stack[T]` | `Map`, `Filter`, `Reduce`, `Max`, `Stack[T]` |
| 12 | [Тестирование](12_testing/LESSON.md) | table-driven, подтесты, fuzz, бенчмарки | `Slugify` + свои тесты |
| 13 | [Горутины](13_goroutines/LESSON.md) | `go`, `WaitGroup`, пул воркеров | `ParallelSum`, `MapParallel`, `ProcessWithWorkers` |
| 14 | [Каналы и select](14_channels/LESSON.md) | буфер, `close`, fan-in, таймауты, утечки | `Generate`, `Merge`, `RecvTimeout`, `FirstOf` |
| 15 | [Синхронизация](15_sync/LESSON.md) | `Mutex`, `RWMutex`, `Once`, `atomic`, порядок блокировок | `SafeMap`, `Counter`, `Lazy`, `Transfer` |
| 16 | [context](16_context/LESSON.md) | отмена, таймаут, значения | `SleepCtx`, `SumUntil`, `CallWithTimeout` |
| 17 | [Ввод-вывод](17_io/LESSON.md) | `io.Reader/Writer`, `bufio`, файлы | `CountLines`, `UpperCopy`, `ParseEnv` |
| 18 | [JSON](18_json/LESSON.md) | теги, `Marshal`/`Unmarshal`, свои форматы | `EncodeUser`, `DecodeUser`, `Cents` |
| 19 | [HTTP](19_http/LESSON.md) | `Handler`, `ServeMux`, middleware, клиент, `httptest` | `NewMux`, `Logging`, `GetJSON` |
| 20 | [Время](20_time/LESSON.md) | формат по эталону, `Duration`, пояса | `ParseDate`, `FormatDuration`, `AddWorkdays` |
| 21 | [Итераторы](21_iterators/LESSON.md) | `iter.Seq`, `range` по функции и числу | `Count`, `Fib`, `TakeSeq`, `Zip` |
| 22 | [Мини-проект: TODO](22_capstone/LESSON.md) | всё вместе: хранилище + REST API | `Store`, `NewHandler` |

## Шпаргалка C# → Go

| C# | Go |
|---|---|
| `var x = 5;` | `x := 5` |
| `List<T>`, `Dictionary<K,V>`, `HashSet<T>` | `[]T`, `map[K]V`, `map[T]struct{}` |
| `foreach (var x in xs)` | `for _, x := range xs` |
| `x ?? y`, `x?.y` | нет; `if x == nil { ... }` |
| `x is T t` | `t, ok := x.(T)` |
| `interface IShape` (явно) | `type Shape interface{...}` (неявно) |
| `class : Base` | встраивание `struct{ Base }` |
| `try/catch/throw` | `if err != nil { return err }`, `errors.Is/As` |
| `using`, `finally` | `defer` |
| `async/await`, `Task` | `go f()`, `chan`, `sync.WaitGroup` |
| `CancellationToken` | `ctx context.Context` первым аргументом |
| `lock` | `sync.Mutex` |
| `Task.WhenAll` | `sync.WaitGroup` / `errgroup` |
| `Func<T,R>` | `func(T) R` |
| `params T[]` | `xs ...T` |
| `nameof`, рефлексия | `reflect` (редко), теги полей |
| LINQ | `slices`, `maps`, `iter`, циклы |
| `ToString()` | `String() string` (`fmt.Stringer`) |
| `IDisposable` | `Close() error` + `defer` |
| `ILogger` | `log/slog` (стандартная библиотека, структурные логи) |
| `appsettings.json` + `IOptions` | `os.Getenv`, `flag`, `encoding/json`, своя структура настроек |

## Десять ловушек (каждая разобрана в уроках)

1. **`nil`-карта:** чтение безопасно, запись паникует (урок 4).
2. **`append` может делить память** между срезами; функция не меняет длину среза вызывающего (урок 3).
3. **`for _, x := range` копирует элемент**: меняй через индекс (урок 8).
4. **Typed nil в интерфейсе:** `return nilPtr` как `error` не равен `nil` (урок 6).
5. **`%v` вместо `%w`** разрывает цепочку ошибок (урок 7).
6. **Порядок обхода карты случаен** — сортируй ключи (урок 4).
7. **Забытый `cancel()`/`Close()`/`Flush()`** — утечки и потерянные данные (уроки 16, 17).
8. **Гонка данных:** карты и счётчики без синхронизации (уроки 13, 15).
9. **Горутина без выхода** — утечка: кто читает/закрывает канал, кто отменяет (урок 14).
10. **`http.Client` без таймаута, `resp.Body` без `Close`, статус не проверен** (урок 19).

## Что дальше

После учебника переходи к [задачам для live coding](../README.md): 40 задач, в таблице они отсортированы по сложности. Начни с лёгких, потом средние и сложные.
