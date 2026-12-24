# Go: задачи для live coding

Задачи в духе собеседований на Go-бэкенд: конкурентность, `context`, `net/http`, `io`, ошибки, дженерики. В заготовке условие и сигнатуры, внутри `panic("not implemented")`. Рядом лежат тесты и решение с разбором.

Нужен Go 1.25 или новее: часть тестов использует `testing/synctest` (фейковое время и проверка утечек горутин), поэтому тесты с паузами проходят мгновенно и без `time.Sleep` в решениях.

Нет опыта в Go? Начни с [учебника для .NET-разработчика](tutorial/README.md): 22 коротких урока с мини-упражнениями, рассчитанных на два дня.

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
| 20 | лёгкая | Строки, руны и байты | [stub.go](tasks/20_runes/stub.go) | [solution.go](tasks/20_runes/solution.go) | `range` по строке, `[]rune`, обрезка без разреза руны, палиндромы, границы графем |
| 21 | лёгкая | Сетка: острова, заливка, кратчайший путь | [stub.go](tasks/21_grid/stub.go) | [solution.go](tasks/21_grid/solution.go) | BFS и DFS без рекурсии, отметка посещения при постановке в очередь, огромные сетки |
| 22 | лёгкая | Интервалы | [stub.go](tasks/22_intervals/stub.go) | [solution.go](tasks/22_intervals/solution.go) | Сортировка копии, слияние, sweep line, вставка в отсортированный список, sentinel-ошибка |
| 38 | лёгкая | Сортировка и коллекции | [stub.go](tasks/38_sorting/stub.go) | [solution.go](tasks/38_sorting/solution.go) | `slices`, `cmp.Or`, бинарный поиск, слияние, дедупликация на месте, естественный порядок |
| 9 | средняя | Параллельная обработка с лимитом | [stub.go](tasks/09_parallelmap/stub.go) | [solution.go](tasks/09_parallelmap/solution.go) | Семафор на канале, первая ошибка отменяет остальных, `recover` в горутине, ожидание всех |
| 10 | средняя | Конвейер каналов и fan-in | [stub.go](tasks/10_fanin/stub.go) | [solution.go](tasks/10_fanin/solution.go) | Кто закрывает канал, `select` с `ctx.Done()`, утечки горутин, проверка через `synctest` |
| 11 | средняя | Ограничитель частоты (token bucket) | [stub.go](tasks/11_ratelimit/stub.go) | [solution.go](tasks/11_ratelimit/solution.go) | Ленивое пополнение, дробная часть интервала, забывание ключей, `Wait` с `context`, `synctest` |
| 12 | средняя | Повторы с экспоненциальной паузой | [stub.go](tasks/12_retry/stub.go) | [solution.go](tasks/12_retry/solution.go) | Backoff с потолком, `Permanent`, отмена во время паузы, `errors.Join`, точное время в `synctest` |
| 13 | средняя | Схлопывание запросов (singleflight) | [stub.go](tasks/13_singleflight/stub.go) | [solution.go](tasks/13_singleflight/solution.go) | Cache stampede, `fn` в своей горутине, отмена одного ожидающего, паника как ошибка |
| 14 | средняя | Плавная остановка HTTP-сервера | [stub.go](tasks/14_graceful/stub.go) | [solution.go](tasks/14_graceful/solution.go) | `Shutdown` против `Close`, свой контекст на остановку, таймаут, `ErrServerClosed`, реальный сокет |
| 15 | средняя | Брокер publish/subscribe | [stub.go](tasks/15_pubsub/stub.go) | [solution.go](tasks/15_pubsub/solution.go) | Неблокирующая отправка, закрытие канала под `RWMutex`, идемпотентная отписка, медленный подписчик |
| 16 | средняя | LRU-кэш на дженериках | [stub.go](tasks/16_lru/stub.go) | [solution.go](tasks/16_lru/solution.go) | `container/list` + `map`, обновление без вытеснения, колбэк после снятия блокировки |
| 23 | средняя | Банковский счёт | [stub.go](tasks/23_account/stub.go) | [solution.go](tasks/23_account/solution.go) | `errors.Is/As`, метод `Is`, порядок блокировок против deadlock, сохранение суммы денег |
| 24 | средняя | TTL-кэш с singleflight | [stub.go](tasks/24_ttlcache/stub.go) | [solution.go](tasks/24_ttlcache/solution.go) | Дженерики, TTL на запись, вытеснение, `GetOrLoad` без блокировки под мьютексом, `synctest` |
| 25 | средняя | Circuit breaker | [stub.go](tasks/25_circuitbreaker/stub.go) | [solution.go](tasks/25_circuitbreaker/solution.go) | Состояния closed/open/half-open, переход по времени, паника как неудача, вызов вне мьютекса |
| 26 | средняя | Конвейер стадий на каналах | [stub.go](tasks/26_pipeline/stub.go) | [solution.go](tasks/26_pipeline/solution.go) | Generate/Map/Ordered/Collect, закрытие каналов, `ctx.Done()` в каждой отправке, отсутствие утечек |
| 27 | средняя | Debounce, throttle и batcher | [stub.go](tasks/27_debounce/stub.go) | [solution.go](tasks/27_debounce/solution.go) | `time.AfterFunc`, гонка Stop/сработал, trailing-вызов, партии по размеру и времени |
| 28 | средняя | JSON API на net/http | [stub.go](tasks/28_jsonapi/stub.go) | [solution.go](tasks/28_jsonapi/solution.go) | ServeMux 1.22, 400 против 422, `MaxBytesReader`, PATCH с указателями, recover, `httptest` |
| 29 | средняя | Свой errgroup с лимитом | [stub.go](tasks/29_errgroup/stub.go) | [solution.go](tasks/29_errgroup/solution.go) | Первая ошибка через `sync.Once`, семафор-канал, `TryGo`, паника в ошибку, отмена контекста |
| 30 | средняя | Кастомный JSON: Duration, Money, Status | [stub.go](tasks/30_jsonmarshal/stub.go) | [solution.go](tasks/30_jsonmarshal/solution.go) | `MarshalJSON`/`UnmarshalJSON`, `TextMarshaler` и ключи map, деньги без float, строгий разбор |
| 32 | средняя | Калькулятор выражений | [stub.go](tasks/32_calc/stub.go) | [solution.go](tasks/32_calc/solution.go) | Рекурсивный спуск, приоритеты и ассоциативность, ошибки с позицией, защита от глубокой вложенности |
| 33 | средняя | Счётчик в скользящем окне и лимитер | [stub.go](tasks/33_slidingwindow/stub.go) | [solution.go](tasks/33_slidingwindow/solution.go) | Корзины с абсолютным номером, ленивая очистка, O(buckets) памяти, атомарность `Allow` |
| 34 | средняя | Trie для автодополнения | [stub.go](tasks/34_trie/stub.go) | [solution.go](tasks/34_trie/solution.go) | Дженерики, руны, порядок обхода map, удаление с очисткой веток, самый длинный префикс |
| 35 | средняя | HTTP-клиент с повторами | [stub.go](tasks/35_httpretry/stub.go) | [solution.go](tasks/35_httpretry/solution.go) | `RoundTripper`, идемпотентность, `GetBody`, дренаж тела, `Retry-After`, отмена контекста |
| 37 | средняя | Медиана потока, топ-K и скользящее среднее | [stub.go](tasks/37_stream/stub.go) | [solution.go](tasks/37_stream/solution.go) | `container/heap`, две кучи, min-heap размера k, кольцевой буфер, дрейф float |
| 39 | средняя | Ленивая инициализация | [stub.go](tasks/39_lazyinit/stub.go) | [solution.go](tasks/39_lazyinit/solution.go) | Пределы `sync.Once`, повтор после ошибки, паника в init, `GetCtx`, stale-while-error |
| 40 | средняя | Итераторы `iter.Seq` и кольцевой буфер | [stub.go](tasks/40_iterators/stub.go) | [solution.go](tasks/40_iterators/solution.go) | range-over-func, ленивые адаптеры, `yield` и break, `iter.Pull` и `stop` |
| 17 | сложная | Пакетная запись (batcher) | [stub.go](tasks/17_batcher/stub.go) | [solution.go](tasks/17_batcher/solution.go) | Одна горутина-владелец, таймер от первого элемента, остановка без закрытия канала, backpressure, `Close(ctx)` |
| 36 | сложная | Взвешенный семафор с честной очередью | [stub.go](tasks/36_semaphore/stub.go) | [solution.go](tasks/36_semaphore/solution.go) | FIFO без голодания, `list.List`, гонка отмены и выдачи, резервирование до пробуждения |
| 31 | сложная | Планировщик отложенных задач | [stub.go](tasks/31_scheduler/stub.go) | [solution.go](tasks/31_scheduler/solution.go) | `container/heap`, пробуждение диспетчера, `Every` без дрейфа, отмена по индексу, `synctest` |

## Структура

```text
golang/
├── go.mod
├── tutorial/                 учебник: NN_тема/ (LESSON.md, demo_test.go, stub.go, solution.go, тесты)
└── tasks/
    └── NN_name/
        ├── types.go          общие типы и ошибки
        ├── stub.go           условие и заготовка (тег !solution)
        ├── solution.go       решение с разбором (тег solution)
        └── name_test.go      тесты
```
