# Go: задачи для live coding

Задачи в духе собеседований на Go-бэкенд: конкурентность, `context`, `net/http`, `io`, ошибки, дженерики. В заготовке условие и сигнатуры, внутри `panic("not implemented")`. Рядом лежат тесты и решение с разбором.

Нужен Go 1.25 или новее: часть тестов использует `testing/synctest` (фейковое время и проверка утечек горутин), поэтому тесты с паузами проходят мгновенно и без `time.Sleep` в решениях.

## Как работать с задачей

1. Открой `stub.go` в папке задачи и прочитай условие. Сначала ответь на вопросы из блока «Подумай, прежде чем писать».
2. Реализуй функции и запусти тесты задачи (из папки `golang/`):

   ```bash
   go test ./tasks/09_parallelmap
   ```

   Пока в заготовке стоит `panic`, пакет падает на первом же тесте. Чтобы идти по одному тесту, добавь `-run TestName`.
3. Если застрял, в заготовке есть «Подсказки»: читай их по одной.
4. Решение с разбором лежит рядом, в `solution.go`. Чтобы прогнать тесты против эталона, добавь тег сборки:

   ```bash
   go test -tags solution ./tasks/09_parallelmap
   go test -tags solution ./...          # все задачи
   ```

   Файлы `stub.go` и `solution.go` подключаются взаимоисключающими тегами (`!solution` и `solution`), поэтому имена и типы в них совпадают. Общие типы и ошибки вынесены в `types.go`.
5. Гонки данных ловит `go test -race ...`, но ему нужен установленный компилятор C (gcc).

## Задачи

Отсортированы по сложности. Начинай с лёгкой.

| # | Сложность | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|---|
| 1 | лёгкая | Самые частые слова | [stub.go](tasks/01_wordcount/stub.go) | [solution.go](tasks/01_wordcount/solution.go) | Руны и `range` по строке, `FieldsFunc`, детерминированная сортировка при случайном обходе `map` |
| 2 | лёгкая | Потокобезопасный счётчик | [stub.go](tasks/02_safecounter/stub.go) | [solution.go](tasks/02_safecounter/solution.go) | Нулевое значение полезно, `sync.Mutex`, pointer receiver, копия карты в `Snapshot` |
| 3 | лёгкая | Ошибки: обёртки, Is и As | [stub.go](tasks/03_errwrap/stub.go) | [solution.go](tasks/03_errwrap/solution.go) | `%w`, sentinel-ошибки и типы, `errors.Is`/`errors.As`, интерфейс в `As`, ошибки `context` |
| 4 | лёгкая | HTTP middleware | [stub.go](tasks/04_middleware/stub.go) | [solution.go](tasks/04_middleware/solution.go) | `http.Handler`, цепочка, ключ контекста, `recover`, `ErrAbortHandler`, `ConstantTimeCompare`, `httptest` |
| 5 | лёгкая | Безопасный разбор JSON-запроса | [stub.go](tasks/05_decodejson/stub.go) | [solution.go](tasks/05_decodejson/solution.go) | `json.Decoder`, `DisallowUnknownFields`, лимит тела, мусор после значения, типизированные ошибки |
| 6 | лёгкая | Срезы без сюрпризов | [stub.go](tasks/06_slices/stub.go) | [solution.go](tasks/06_slices/solution.go) | Общий массив, `append` и ёмкость, полное выражение среза, обнуление хвоста для GC |
| 7 | лёгкая | Дженерики: множество и функции | [stub.go](tasks/07_generics/stub.go) | [solution.go](tasks/07_generics/solution.go) | `comparable` и `any`, методы без своих параметров типа, нулевое значение, пустой срез против `nil` |
| 8 | лёгкая | io.Reader и io.Writer | [stub.go](tasks/08_readers/stub.go) | [solution.go](tasks/08_readers/solution.go) | Обёртки над потоком, `n > 0` вместе с ошибкой, частичная запись, строки длиннее 64 КБ |
| 18 | лёгкая | Конфигурация из окружения | [stub.go](tasks/18_envconfig/stub.go) | [solution.go](tasks/18_envconfig/solution.go) | 12-factor, `errors.Join`, подстановка `getenv`, секреты не попадают в ошибки и логи |
| 19 | лёгкая | Анализ access-лога | [stub.go](tasks/19_accesslog/stub.go) | [solution.go](tasks/19_accesslog/solution.go) | Потоковое чтение, грязные данные, перцентиль nearest-rank, детерминированный топ |
| 9 | средняя | Параллельная обработка с лимитом | [stub.go](tasks/09_parallelmap/stub.go) | [solution.go](tasks/09_parallelmap/solution.go) | Семафор на канале, первая ошибка отменяет остальных, `recover` в горутине, ожидание всех |
| 10 | средняя | Конвейер каналов и fan-in | [stub.go](tasks/10_fanin/stub.go) | [solution.go](tasks/10_fanin/solution.go) | Кто закрывает канал, `select` с `ctx.Done()`, утечки горутин, проверка через `synctest` |
| 11 | средняя | Ограничитель частоты (token bucket) | [stub.go](tasks/11_ratelimit/stub.go) | [solution.go](tasks/11_ratelimit/solution.go) | Ленивое пополнение, дробная часть интервала, забывание ключей, `Wait` с `context`, `synctest` |
| 12 | средняя | Повторы с экспоненциальной паузой | [stub.go](tasks/12_retry/stub.go) | [solution.go](tasks/12_retry/solution.go) | Backoff с потолком, `Permanent`, отмена во время паузы, `errors.Join`, точное время в `synctest` |
| 13 | средняя | Схлопывание запросов (singleflight) | [stub.go](tasks/13_singleflight/stub.go) | [solution.go](tasks/13_singleflight/solution.go) | Cache stampede, `fn` в своей горутине, отмена одного ожидающего, паника как ошибка |
| 14 | средняя | Плавная остановка HTTP-сервера | [stub.go](tasks/14_graceful/stub.go) | [solution.go](tasks/14_graceful/solution.go) | `Shutdown` против `Close`, свой контекст на остановку, таймаут, `ErrServerClosed`, реальный сокет |
| 15 | средняя | Брокер publish/subscribe | [stub.go](tasks/15_pubsub/stub.go) | [solution.go](tasks/15_pubsub/solution.go) | Неблокирующая отправка, закрытие канала под `RWMutex`, идемпотентная отписка, медленный подписчик |
| 16 | средняя | LRU-кэш на дженериках | [stub.go](tasks/16_lru/stub.go) | [solution.go](tasks/16_lru/solution.go) | `container/list` + `map`, обновление без вытеснения, колбэк после снятия блокировки |
| 17 | сложная | Пакетная запись (batcher) | [stub.go](tasks/17_batcher/stub.go) | [solution.go](tasks/17_batcher/solution.go) | Одна горутина-владелец, таймер от первого элемента, остановка без закрытия канала, backpressure, `Close(ctx)` |

## Структура

```text
golang/
├── go.mod
└── tasks/
    └── NN_name/
        ├── types.go          общие типы и ошибки
        ├── stub.go           условие и заготовка (тег !solution)
        ├── solution.go       решение с разбором (тег solution)
        └── name_test.go      тесты
```
