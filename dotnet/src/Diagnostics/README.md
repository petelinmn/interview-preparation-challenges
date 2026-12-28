# Диагностика продакшена

Пять «больных» программ. Твоя задача — как на дежурстве: по симптомам найти
причину **инструментами**, не читая код, и предложить исправление.

## Подготовка

```bash
dotnet tool install -g dotnet-counters
dotnet tool install -g dotnet-dump
dotnet tool install -g dotnet-trace
```

Запуск (из `dotnet/`), сценарий от 1 до 5:

```bash
dotnet run -c Release --project src/Diagnostics -- 1
```

Программа печатает свой PID. Инструменты запускай во втором терминале.
`Scenarios.cs` не открывай: там ответы.

## Как отвечать

Для каждого сценария запиши: симптом → какие метрики это показали → что нашлось
в дампе или трассе → причина → исправление → как заметить это в проде раньше.

## Основные команды

| Зачем | Команда |
|---|---|
| Метрики вживую | `dotnet-counters monitor -p <pid> --counters System.Runtime` |
| Снять дамп | `dotnet-dump collect -p <pid> -o app.dmp` |
| Открыть дамп | `dotnet-dump analyze app.dmp` |
| Профиль CPU | `dotnet-trace collect -p <pid> --duration 00:00:10 --format Speedscope` |

Команды внутри `dotnet-dump analyze`: `dumpheap -stat`, `dumpheap -type <Имя>`,
`gcroot <адрес>`, `clrthreads`, `clrstack -all`, `parallelstacks`, `syncblk`,
`threadpool`.

Счётчики с пометкой `/ 1 sec` показывают прирост за секунду, а не текущее значение.

## Сценарии

### 1. «Память растёт, раз в сутки OOM»

<details><summary>Подсказка</summary>

Сними два дампа с паузой в минуту и сравни `dumpheap -stat`. Для растущего типа
возьми один адрес и спроси `gcroot`.

</details>
<details><summary>Разбор</summary>

Растут `byte[]` и `ReportSession`. `gcroot` показывает цепочку от статического
события: подписка без отписки. Исправление: `IDisposable` с `-=`, либо не делать
событие статическим. В проде: алерт на рост `gc.last_collection.memory.committed_size`.

</details>

### 2. «Сервис отвечает всё медленнее, а CPU почти свободен»

<details><summary>Подсказка</summary>

Смотри `dotnet.thread_pool.thread.count` и `dotnet.thread_pool.queue.length`.
Потом `parallelstacks` в дампе: где стоят потоки?

</details>
<details><summary>Разбор</summary>

Очередь пула и число потоков растут, обработанных запросов всё сильнее меньше, чем полученных. Стеки стоят на
`Task.Wait`: sync-over-async. Каждый «запрос» занимает поток на всё время
ожидания. Исправление: `await` до самого верха. `SetMinThreads` только
маскирует проблему.

</details>

### 3. «Две операции зависли и не завершаются»

<details><summary>Подсказка</summary>

`syncblk`, затем `clrthreads` и `clrstack -all`.

</details>
<details><summary>Разбор</summary>

Потоки `transfer` и `audit` держат по одному замку и ждут чужой: замки берутся в
разном порядке. Исправление: единый порядок захвата или один замок; для защиты —
`Monitor.TryEnter` с таймаутом и логированием.

</details>

### 4. «Одно ядро занято на 100%, запросы этого типа не отвечают»

<details><summary>Подсказка</summary>

Сними `dotnet-trace` и открой файл на https://www.speedscope.app или посмотри
`clrstack -all` в дампе.

</details>
<details><summary>Разбор</summary>

Стек целиком внутри `Regex`: шаблон `^(\w+\s?)*$` на почти подходящей строке
перебирает экспоненциальное число вариантов (ReDoS). Исправление: переписать
шаблон без вложенных квантификаторов, задать `matchTimeout` или
`RegexOptions.NonBacktracking`, ограничить длину ввода.

</details>

### 5. «Паузы и высокий расход памяти без роста кучи»

<details><summary>Подсказка</summary>

`dotnet.gc.heap.total_allocated`, `dotnet.gc.collections` по поколениям,
`dotnet.gc.pause.time`.

</details>
<details><summary>Разбор</summary>

Огромная скорость выделения и частые сборки: `+=` строк в цикле копирует всю
строку каждый раз (O(n²)), а строки длиннее 85 000 байт попадают в LOH.
Исправление: `StringBuilder` или запись сразу в поток.

</details>

## Медленный запрос к базе

Эта тренировка живёт в PostgreSQL: [задания на EXPLAIN и индексы](../../../postgresql/README.md).
Для системы из нескольких сервисов возьми [учебный проект](../../../dotnet-microservices/README.md),
запусти нагрузку и найди самое медленное место по метрикам.
