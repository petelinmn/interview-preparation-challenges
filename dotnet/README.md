# C# / .NET: задачи для live coding

Набор задач в формате live coding. Каждая задача — это заготовка с условием
в комментариях и `throw new NotImplementedException()`, плюс набор тестов,
которые проверяют требования из условия.

## Как работать с задачей

1. Открой файл-заготовку и прочитай условие. Сначала ответь (вслух или в
   комментарии) на вопросы из блока «Подумай, прежде чем писать».
2. Реализуй класс и запусти тесты задачи (из папки `dotnet/`):

   ```
   dotnet test --filter "FullyQualifiedName~Task10_"
   ```

3. Если застрял, в некоторых заготовках есть блок «Подсказки»: читай их по одной.
4. Готовое решение с разбором лежит рядом, в папке `Solution/` задачи.
   Чтобы прогнать тесты против эталона, поменяй в начале тестового файла
   `using Tasks.Task10_Brackets;` на `using Tasks.Task10_Brackets.Solution;`.

Задачи пронумерованы в порядке появления, а ниже сгруппированы по сложности: от уровня 0 (ознакомительные) до уровня 3. В уровнях 1 и 2 по 20 задач, в уровне 0 — 50, в уровне 3 — 5. Отдельно, вне уровней, лежат задачи на упорядоченные коллекции (143–152) задачи с собеседований, [code review](#найди-ошибки-code-review) (153–162), [алгоритмы](#деревья-бинарный-поиск-dp-перебор) (163–172) и [ASP.NET Core / EF Core](#aspnet-core-и-ef-core) (173–180).

## Разминка

| Задача | Файл | О чём |
|---|---|---|
| Вопросы по async/await | [src/Warmup/Program.cs](src/Warmup/Program.cs) | Порядок выполнения, `.Result` и deadlock, отложенное выполнение LINQ. Ответь, не запуская, потом проверь: `dotnet run --project src/Warmup` |

## Уровень 0 — ознакомительные

Очень простые задачи на возможности языка и библиотеки: по одной фиче на задачу. Подходят, чтобы освоиться с C# перед основными уровнями. Задачи 65–78 — примитивы синхронизации и многопоточность, 79–94 — частые слабые места языка. Задачи с пометкой «викторина» (80, 82, 83, 87, 88) нужно решать в голове: впиши предсказание в метод `Expected()`, а тест сверит его с реальным поведением кода.

| # | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|
| 30 | Строки | [TextUtils.cs](src/Tasks/Task30_Strings/TextUtils.cs) | [Solution](src/Tasks/Task30_Strings/Solution/TextUtils.cs) | Методы `string`, `StringBuilder`, `Split`/`Join`, сравнение с культурой и без |
| 31 | LINQ-разминка | [LinqWarmup.cs](src/Tasks/Task31_Linq/LinqWarmup.cs) | [Solution](src/Tasks/Task31_Linq/Solution/LinqWarmup.cs) | `Where`/`Select`/`GroupBy`/`OrderBy`, отложенное выполнение |
| 32 | Pattern matching | [Describer.cs](src/Tasks/Task32_PatternMatching/Describer.cs) | [Solution](src/Tasks/Task32_PatternMatching/Solution/Describer.cs) | `switch`-выражения, паттерны свойств, relational и `is not` |
| 33 | Record `Money` | [Money.cs](src/Tasks/Task33_Records/Money.cs) | [Solution](src/Tasks/Task33_Records/Solution/Money.cs) | `record`, `with`, равенство по значению, валидация в конструкторе |
| 34 | Работа с null | [NullSafe.cs](src/Tasks/Task34_NullHandling/NullSafe.cs) | [Solution](src/Tasks/Task34_NullHandling/Solution/NullSafe.cs) | `?.`, `??`, `??=`, nullable reference types |
| 35 | Кортежи | [TupleWarmup.cs](src/Tasks/Task35_Tuples/TupleWarmup.cs) | [Solution](src/Tasks/Task35_Tuples/Solution/TupleWarmup.cs) | Возврат нескольких значений, деконструкция, именованные элементы |
| 36 | Методы расширения | [StringExtensions.cs](src/Tasks/Task36_Extensions/StringExtensions.cs) | [Solution](src/Tasks/Task36_Extensions/Solution/StringExtensions.cs) | `this`-параметры, расширения для `string` и `IEnumerable<T>` |
| 37 | Обобщения | [GenericWarmup.cs](src/Tasks/Task37_Generics/GenericWarmup.cs) | [Solution](src/Tasks/Task37_Generics/Solution/GenericWarmup.cs) | Ограничения `where`, обобщённые методы и типы, `default` |
| 38 | Итераторы | [Sequences.cs](src/Tasks/Task38_Iterators/Sequences.cs) | [Solution](src/Tasks/Task38_Iterators/Solution/Sequences.cs) | `yield return`, ленивость, бесконечные последовательности |
| 39 | IDisposable и `using` | [ScopedLog.cs](src/Tasks/Task39_Disposable/ScopedLog.cs) | [Solution](src/Tasks/Task39_Disposable/Solution/ScopedLog.cs) | Освобождение ресурсов, порядок `Dispose`, `using`-декларации |
| 40 | Исключения | [AgeParser.cs](src/Tasks/Task40_Exceptions/AgeParser.cs) | [Solution](src/Tasks/Task40_Exceptions/Solution/AgeParser.cs) | `try`/`catch`/`finally`, свои исключения, фильтры `when` |
| 41 | Делегаты и события | [ObservableCounter.cs](src/Tasks/Task41_Delegates/ObservableCounter.cs) | [Solution](src/Tasks/Task41_Delegates/Solution/ObservableCounter.cs) | `Action`/`Func`, `event`, замыкания и захват переменных |
| 42 | Коллекции | [CollectionsWarmup.cs](src/Tasks/Task42_Collections/CollectionsWarmup.cs) | [Solution](src/Tasks/Task42_Collections/Solution/CollectionsWarmup.cs) | `Dictionary`, `HashSet`, `Queue`, `SortedDictionary`: что и когда |
| 43 | Форматирование | [ReceiptFormatter.cs](src/Tasks/Task43_Formatting/ReceiptFormatter.cs) | [Solution](src/Tasks/Task43_Formatting/Solution/ReceiptFormatter.cs) | Интерполяция, форматные строки, `CultureInfo` |
| 44 | Дата и время | [DateHelpers.cs](src/Tasks/Task44_DateTime/DateHelpers.cs) | [Solution](src/Tasks/Task44_DateTime/Solution/DateHelpers.cs) | `DateOnly`, `TimeSpan`, границы месяцев, високосные годы |
| 45 | `[Flags]` enum | [Permissions.cs](src/Tasks/Task45_FlagsEnum/Permissions.cs) | [Solution](src/Tasks/Task45_FlagsEnum/Solution/Permissions.cs) | Битовые операции, `HasFlag`, комбинации прав |
| 46 | Дробь (struct) | [Fraction.cs](src/Tasks/Task46_Fraction/Fraction.cs) | [Solution](src/Tasks/Task46_Fraction/Solution/Fraction.cs) | `struct`, перегрузка операторов, `IEquatable<T>`, нормализация |
| 47 | Сетка `Grid<T>` | [Grid.cs](src/Tasks/Task47_Grid/Grid.cs) | [Solution](src/Tasks/Task47_Grid/Solution/Grid.cs) | Индексаторы, `IEnumerable<T>`, проверка границ |
| 48 | Семантика значений | [ValueSemantics.cs](src/Tasks/Task48_ValueSemantics/ValueSemantics.cs) | [Solution](src/Tasks/Task48_ValueSemantics/Solution/ValueSemantics.cs) | `class` против `struct` против `record struct`, копирование |
| 49 | `params`, `ref`/`out`/`in` | [LanguageTricks.cs](src/Tasks/Task49_ParamsAndLocals/LanguageTricks.cs) | [Solution](src/Tasks/Task49_ParamsAndLocals/Solution/LanguageTricks.cs) | Локальные функции, `checked`, передача параметров |
| 65 | Блокирующая очередь | [BlockingQueue.cs](src/Tasks/Task65_Monitor/BlockingQueue.cs) | [Solution](src/Tasks/Task65_Monitor/Solution/BlockingQueue.cs) | `lock`, `Monitor.Wait`/`PulseAll`, ожидание в цикле, таймаут |
| 66 | Ограничитель параллелизма | [ConcurrencyGate.cs](src/Tasks/Task66_Semaphore/ConcurrencyGate.cs) | [Solution](src/Tasks/Task66_Semaphore/Solution/ConcurrencyGate.cs) | `SemaphoreSlim`, `WaitAsync`, `Release` в `finally`, отмена ожидания |
| 67 | Сигналы между потоками | [Signals.cs](src/Tasks/Task67_Events/Signals.cs) | [Solution](src/Tasks/Task67_Events/Solution/Signals.cs) | `ManualResetEventSlim` и `AutoResetEvent`: «ворота» и «турникет» |
| 68 | Запустить всё и дождаться | [ForkJoin.cs](src/Tasks/Task68_Countdown/ForkJoin.cs) | [Solution](src/Tasks/Task68_Countdown/Solution/ForkJoin.cs) | `CountdownEvent`, сбор исключений, таймаут без `Dispose` |
| 69 | Работа по фазам | [PhasedWork.cs](src/Tasks/Task69_Barrier/PhasedWork.cs) | [Solution](src/Tasks/Task69_Barrier/Solution/PhasedWork.cs) | `Barrier`, post-phase действие, `RemoveParticipant`, выделенные потоки |
| 70 | Хранилище «читают чаще, чем пишут» | [ReadMostlyStore.cs](src/Tasks/Task70_ReadWriteLock/ReadMostlyStore.cs) | [Solution](src/Tasks/Task70_ReadWriteLock/Solution/ReadMostlyStore.cs) | `ReaderWriterLockSlim`, upgradeable read, `GetOrAdd` без дублей |
| 71 | Атомарные операции | [AtomicOps.cs](src/Tasks/Task71_Interlocked/AtomicOps.cs) | [Solution](src/Tasks/Task71_Interlocked/Solution/AtomicOps.cs) | `Interlocked`, CAS-цикл, `Volatile`, «ровно один раз» |
| 72 | Отмена операций | [CancellationWarmup.cs](src/Tasks/Task72_Cancellation/CancellationWarmup.cs) | [Solution](src/Tasks/Task72_Cancellation/Solution/CancellationWarmup.cs) | `CancellationToken`, `Register`, linked-токены, таймаут против отмены |
| 73 | `Lazy<T>` и потокобезопасность | [LazyInit.cs](src/Tasks/Task73_Lazy/LazyInit.cs) | [Solution](src/Tasks/Task73_Lazy/Solution/LazyInit.cs) | `LazyThreadSafetyMode`, кэширование исключений |
| 74 | Ambient-контекст | [AmbientContext.cs](src/Tasks/Task74_AmbientContext/AmbientContext.cs) | [Solution](src/Tasks/Task74_AmbientContext/Solution/AmbientContext.cs) | `AsyncLocal` против `ThreadLocal`, поток через `await` |
| 75 | `ConcurrentDictionary` | [WordIndex.cs](src/Tasks/Task75_ConcurrentDictionary/WordIndex.cs) | [Solution](src/Tasks/Task75_ConcurrentDictionary/Solution/WordIndex.cs) | `AddOrUpdate`, `GetOrAdd` и повторные вызовы фабрики, `Lazy` в значениях |
| 76 | Ловушки `Task` | [TaskPitfalls.cs](src/Tasks/Task76_TaskPitfalls/TaskPitfalls.cs) | [Solution](src/Tasks/Task76_TaskPitfalls/Solution/TaskPitfalls.cs) | `WhenAll` и все исключения, `async void`, `.Result` против `GetAwaiter().GetResult()` |
| 77 | Потоки руками | [ThreadBasics.cs](src/Tasks/Task77_Threads/ThreadBasics.cs) | [Solution](src/Tasks/Task77_Threads/Solution/ThreadBasics.cs) | `Thread`, `Join`, foreground/background, захват переменной цикла |
| 78 | `Parallel.ForEachAsync` и PLINQ | [ParallelLoops.cs](src/Tasks/Task78_ParallelForEach/ParallelLoops.cs) | [Solution](src/Tasks/Task78_ParallelForEach/Solution/ParallelLoops.cs) | Ограничение параллелизма, порядок в PLINQ, потокобезопасные результаты |
| 79 | Равенство объектов | [ProductCode.cs](src/Tasks/Task79_Equality/ProductCode.cs) | [Solution](src/Tasks/Task79_Equality/Solution/ProductCode.cs) | `Equals`/`GetHashCode`/`==`, `IEquatable<T>`, ключ словаря |
| 80 | Упаковка и generic math | [BoxingAndNumbers.cs](src/Tasks/Task80_Boxing/BoxingAndNumbers.cs) | [Solution](src/Tasks/Task80_Boxing/Solution/BoxingAndNumbers.cs) | Boxing/unboxing, `INumber<T>`, викторина про `object` |
| 81 | Числа: подводные камни | [NumberTraps.cs](src/Tasks/Task81_Numbers/NumberTraps.cs) | [Solution](src/Tasks/Task81_Numbers/Solution/NumberTraps.cs) | Переполнение, `%` для отрицательных, `double`, округление `decimal` |
| 82 | Порядок инициализации (викторина) | [InitOrderQuiz.cs](src/Tasks/Task82_InitOrder/InitOrderQuiz.cs) | [Solution](src/Tasks/Task82_InitOrder/Solution/InitOrderQuiz.cs) | Поля, конструкторы базы и наследника, виртуальный вызов в конструкторе, статика |
| 83 | Полиморфизм (викторина) | [PolymorphismQuiz.cs](src/Tasks/Task83_Polymorphism/PolymorphismQuiz.cs) | [Solution](src/Tasks/Task83_Polymorphism/Solution/PolymorphismQuiz.cs) | `virtual`/`override` против `new`, выбор перегрузки, `dynamic` |
| 84 | Явные интерфейсы и default-методы | [ExplicitInterfaces.cs](src/Tasks/Task84_Interfaces/ExplicitInterfaces.cs) | [Solution](src/Tasks/Task84_Interfaces/Solution/ExplicitInterfaces.cs) | Explicit implementation, default interface members |
| 85 | Сортировка | [SortingWarmup.cs](src/Tasks/Task85_Sorting/SortingWarmup.cs) | [Solution](src/Tasks/Task85_Sorting/Solution/SortingWarmup.cs) | Устойчивость, `ThenBy`, компараторы, null |
| 86 | Изменение коллекции при обходе | [SafeMutation.cs](src/Tasks/Task86_Mutation/SafeMutation.cs) | [Solution](src/Tasks/Task86_Mutation/Solution/SafeMutation.cs) | Версии `List<T>`, удаление за O(n), copy-on-write для событий |
| 87 | Изменяемые структуры (викторина) | [StructQuiz.cs](src/Tasks/Task87_MutableStruct/StructQuiz.cs) | [Solution](src/Tasks/Task87_MutableStruct/Solution/StructQuiz.cs) | Копирование `struct`, defensive copy, `ref`-локальные |
| 88 | `Nullable<T>` | [NullableValues.cs](src/Tasks/Task88_NullableValues/NullableValues.cs) | [Solution](src/Tasks/Task88_NullableValues/Solution/NullableValues.cs) | Поднятые операторы, трёхзначная логика `bool?`, викторина |
| 89 | Разбор `enum` | [EnumParsing.cs](src/Tasks/Task89_Enums/EnumParsing.cs) | [Solution](src/Tasks/Task89_Enums/Solution/EnumParsing.cs) | Ловушки `Enum.TryParse`, `IsDefined`, `default(enum)` |
| 90 | Современный синтаксис C# | [ModernSyntax.cs](src/Tasks/Task90_ModernSyntax/ModernSyntax.cs) | [Solution](src/Tasks/Task90_ModernSyntax/Solution/ModernSyntax.cs) | Первичные конструкторы, `required`/`init`, выражения коллекций, диапазоны |
| 91 | Вариантность | [VarianceWarmup.cs](src/Tasks/Task91_Variance/VarianceWarmup.cs) | [Solution](src/Tasks/Task91_Variance/Solution/VarianceWarmup.cs) | `in`/`out`, ковариантность массивов, `Action`/`Func` |
| 92 | `IAsyncDisposable` | [AsyncResources.cs](src/Tasks/Task92_AsyncDisposable/AsyncResources.cs) | [Solution](src/Tasks/Task92_AsyncDisposable/Solution/AsyncResources.cs) | `await using`, `await foreach` с `break`, идемпотентный `DisposeAsync` |
| 93 | Проверка аргументов в итераторах | [SafeIterators.cs](src/Tasks/Task93_IteratorValidation/SafeIterators.cs) | [Solution](src/Tasks/Task93_IteratorValidation/Solution/SafeIterators.cs) | Отложенное выполнение `yield`, внешний метод + локальный итератор |
| 94 | Подводные камни `record` | [Cart.cs](src/Tasks/Task94_RecordTraps/Cart.cs) | [Solution](src/Tasks/Task94_RecordTraps/Solution/Cart.cs) | Равенство коллекций, поверхностный `with`, защитная копия |

## Уровень 1 — лёгкие

Одна идея и одна структура данных на задачу. Хорошо подходят для разогрева.

| # | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|
| 10 | Проверка скобок | [BracketValidator.cs](src/Tasks/Task10_Brackets/BracketValidator.cs) | [Solution](src/Tasks/Task10_Brackets/Solution/BracketValidator.cs) | Стек, позиция первой ошибки, без рекурсии |
| 11 | Стек с минимумом за O(1) | [MinStack.cs](src/Tasks/Task11_MinStack/MinStack.cs) | [Solution](src/Tasks/Task11_MinStack/Solution/MinStack.cs) | Хранение вспомогательного состояния, дубликаты |
| 12 | Кольцевой буфер | [RingBuffer.cs](src/Tasks/Task12_RingBuffer/RingBuffer.cs) | [Solution](src/Tasks/Task12_RingBuffer/Solution/RingBuffer.cs) | Индексная арифметика, `IEnumerable<T>`, утечки ссылок |
| 13 | Потокобезопасный счётчик запросов | [RequestCounter.cs](src/Tasks/Task13_RequestCounter/RequestCounter.cs) | [Solution](src/Tasks/Task13_RequestCounter/Solution/RequestCounter.cs) | Первая задача на многопоточность: `Interlocked`, почему `dict[key]++` не атомарен |
| 14 | Параллельная загрузка | [ParallelFetcher.cs](src/Tasks/Task14_ParallelFetch/ParallelFetcher.cs) | [Solution](src/Tasks/Task14_ParallelFetch/Solution/ParallelFetcher.cs) | `Task.WhenAll`, порядок результатов, ошибки по отдельности, отмена |
| 15 | Повтор операции (retry) | [Retry.cs](src/Tasks/Task15_Retry/Retry.cs) | [Solution](src/Tasks/Task15_Retry/Solution/Retry.cs) | `await` в цикле, `Task.Delay`, фильтры исключений, отмена против таймаута |
| 16 | Банковский счёт | [BankAccount.cs](src/Tasks/Task16_BankAccount/BankAccount.cs) | [Solution](src/Tasks/Task16_BankAccount/Solution/BankAccount.cs) | `lock`, «проверить и изменить», deadlock и порядок захвата |
| 17 | Первый успешный ответ | [FirstSuccessful.cs](src/Tasks/Task17_FirstSuccess/FirstSuccessful.cs) | [Solution](src/Tasks/Task17_FirstSuccess/Solution/FirstSuccessful.cs) | `Task.WhenAny`, связанные токены отмены, «проигравшие» задачи |
| 18 | Ping-Pong | [PingPong.cs](src/Tasks/Task18_PingPong/PingPong.cs) | [Solution](src/Tasks/Task18_PingPong/Solution/PingPong.cs) | `SemaphoreSlim` для сигналов между потоками, асинхронное ожидание |
| 24 | Параллельная сумма | [ParallelSum.cs](src/Tasks/Task24_ParallelSum/ParallelSum.cs) | [Solution](src/Tasks/Task24_ParallelSum/Solution/ParallelSum.cs) | `Parallel.For`, локальное состояние потока, CPU против IO |
| 25 | Максимум без lock | [MaxTracker.cs](src/Tasks/Task25_MaxTracker/MaxTracker.cs) | [Solution](src/Tasks/Task25_MaxTracker/Solution/MaxTracker.cs) | `Interlocked.CompareExchange`, CAS-цикл |
| 26 | Таймаут операции | [WithTimeout.cs](src/Tasks/Task26_Timeout/WithTimeout.cs) | [Solution](src/Tasks/Task26_Timeout/Solution/WithTimeout.cs) | `WaitAsync`, кооперативная отмена, таймаут против отмены |
| 27 | Callback в Task | [CallbackAdapter.cs](src/Tasks/Task27_CallbackToTask/CallbackAdapter.cs) | [Solution](src/Tasks/Task27_CallbackToTask/Solution/CallbackAdapter.cs) | `TaskCompletionSource`, `TrySet*`, продолжения |
| 28 | Постраничное чтение | [Paginator.cs](src/Tasks/Task28_Pagination/Paginator.cs) | [Solution](src/Tasks/Task28_Pagination/Solution/Paginator.cs) | `IAsyncEnumerable<T>`, ленивость, `[EnumeratorCancellation]` |
| 29 | Разбор `key=value` без аллокаций | [KeyValueParser.cs](src/Tasks/Task29_SpanParser/KeyValueParser.cs) | [Solution](src/Tasks/Task29_SpanParser/Solution/KeyValueParser.cs) | `ReadOnlySpan<char>`, срезы вместо `Substring`, `Span` против `Memory<T>` |
| 50 | Two Sum | [TwoSum.cs](src/Tasks/Task50_TwoSum/TwoSum.cs) | [Solution](src/Tasks/Task50_TwoSum/Solution/TwoSum.cs) | `Dictionary` для поиска пары, один проход, переполнение `int` |
| 51 | Группы анаграмм | [AnagramGroups.cs](src/Tasks/Task51_Anagrams/AnagramGroups.cs) | [Solution](src/Tasks/Task51_Anagrams/Solution/AnagramGroups.cs) | Нормализованный ключ, `GroupBy`, порядок результата |
| 52 | Сжатие RLE | [RunLengthEncoding.cs](src/Tasks/Task52_RunLength/RunLengthEncoding.cs) | [Solution](src/Tasks/Task52_RunLength/Solution/RunLengthEncoding.cs) | Кодирование и декодирование, граничные случаи, `StringBuilder` |
| 53 | Очередь на двух стеках | [StackQueue.cs](src/Tasks/Task53_StackQueue/StackQueue.cs) | [Solution](src/Tasks/Task53_StackQueue/Solution/StackQueue.cs) | Амортизированная сложность O(1), перелив стеков |
| 54 | Запись частями | [ChunkedWriter.cs](src/Tasks/Task54_ChunkedWriter/ChunkedWriter.cs) | [Solution](src/Tasks/Task54_ChunkedWriter/Solution/ChunkedWriter.cs) | `ReadOnlyMemory<byte>`, `Stream.WriteAsync`, срезы без копирования |

## Уровень 2 — средние

Несколько структур данных вместе или первая асинхронность. Много граничных случаев.

| # | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|
| 1b | LRU-кэш (однопоточный) | [SimpleLruCache.cs](src/Tasks/Task1b_SimpleLru/SimpleLruCache.cs) | — (решено тобой) | `Dictionary` + `LinkedList`, O(1) на операцию |
| 6 | Автодополнение (Trie) | [AutocompleteTrie.cs](src/Tasks/Task6_Trie/AutocompleteTrie.cs) | [Solution](src/Tasks/Task6_Trie/Solution/AutocompleteTrie.cs) | Деревья, обход в глубину с остановкой, удаление веток |
| 8 | Множество интервалов | [IntervalSet.cs](src/Tasks/Task8_IntervalSet/IntervalSet.cs) | [Solution](src/Tasks/Task8_IntervalSet/Solution/IntervalSet.cs) | Бинарный поиск, слияние и вырезание, полуоткрытые интервалы |
| 7 | AsyncLazy | [AsyncLazy.cs](src/Tasks/Task7_AsyncLazy/AsyncLazy.cs) | [Solution](src/Tasks/Task7_AsyncLazy/Solution/AsyncLazy.cs) | `TaskCompletionSource`, ошибка не кэшируется, отмена ожидания |
| 9 | Асинхронный lock по ключу | [KeyedAsyncLock.cs](src/Tasks/Task9_KeyedLock/KeyedAsyncLock.cs) | [Solution](src/Tasks/Task9_KeyedLock/Solution/KeyedAsyncLock.cs) | `SemaphoreSlim`, счётчик ссылок, утечка ключей, гонка при удалении |
| 19 | Circuit breaker | [CircuitBreaker.cs](src/Tasks/Task19_CircuitBreaker/CircuitBreaker.cs) | [Solution](src/Tasks/Task19_CircuitBreaker/Solution/CircuitBreaker.cs) | Конечный автомат, `lock` вокруг состояния, а не вызова, устаревшие результаты |
| 20 | Асинхронный debounce | [Debouncer.cs](src/Tasks/Task20_Debouncer/Debouncer.cs) | [Solution](src/Tasks/Task20_Debouncer/Solution/Debouncer.cs) | Отмена паузы, `CancellationTokenSource` на вызов, гонка «таймер против нового вызова» |
| 21 | Объединение в пачки | [Batcher.cs](src/Tasks/Task21_Batcher/Batcher.cs) | [Solution](src/Tasks/Task21_Batcher/Solution/Batcher.cs) | `TaskCompletionSource` на пачку, сброс по размеру или времени |
| 22 | Конвейер на `Channel<T>` | [Pipeline.cs](src/Tasks/Task22_Pipeline/Pipeline.cs) | [Solution](src/Tasks/Task22_Pipeline/Solution/Pipeline.cs) | Backpressure, закрытие каналов, остановка всех стадий по первой ошибке |
| 23 | Периодическая фоновая задача | [PeriodicWorker.cs](src/Tasks/Task23_PeriodicWorker/PeriodicWorker.cs) | [Solution](src/Tasks/Task23_PeriodicWorker/Solution/PeriodicWorker.cs) | Фоновый цикл, graceful shutdown, почему не `async void` |
| 55 | Min-куча | [MinHeap.cs](src/Tasks/Task55_MinHeap/MinHeap.cs) | [Solution](src/Tasks/Task55_MinHeap/Solution/MinHeap.cs) | Массив как дерево, `SiftUp`/`SiftDown`, `IComparer<T>` |
| 56 | Кратчайший путь в лабиринте | [Maze.cs](src/Tasks/Task56_Maze/Maze.cs) | [Solution](src/Tasks/Task56_Maze/Solution/Maze.cs) | BFS по сетке, восстановление пути |
| 57 | Порядок зависимостей | [DependencyResolver.cs](src/Tasks/Task57_TopoSort/DependencyResolver.cs) | [Solution](src/Tasks/Task57_TopoSort/Solution/DependencyResolver.cs) | Топологическая сортировка (Кана), обнаружение циклов |
| 58 | Бегущая медиана | [RunningMedian.cs](src/Tasks/Task58_RunningMedian/RunningMedian.cs) | [Solution](src/Tasks/Task58_RunningMedian/Solution/RunningMedian.cs) | Две кучи (`PriorityQueue`), балансировка |
| 59 | Калькулятор выражений | [Calculator.cs](src/Tasks/Task59_Calculator/Calculator.cs) | [Solution](src/Tasks/Task59_Calculator/Solution/Calculator.cs) | Рекурсивный спуск, приоритеты и скобки, унарный минус |
| 60 | Слияние K отсортированных потоков | [KWayMerge.cs](src/Tasks/Task60_KWayMerge/KWayMerge.cs) | [Solution](src/Tasks/Task60_KWayMerge/Solution/KWayMerge.cs) | `PriorityQueue`, ленивое слияние, бесконечные источники |
| 61 | Union-Find | [UnionFind.cs](src/Tasks/Task61_UnionFind/UnionFind.cs) | [Solution](src/Tasks/Task61_UnionFind/Solution/UnionFind.cs) | Сжатие путей, ранги, подсчёт компонент |
| 62 | Максимум в скользящем окне | [SlidingWindow.cs](src/Tasks/Task62_SlidingWindow/SlidingWindow.cs) | [Solution](src/Tasks/Task62_SlidingWindow/Solution/SlidingWindow.cs) | Монотонная дека, O(n) |
| 63 | Консистентное хеширование | [ConsistentHashRing.cs](src/Tasks/Task63_ConsistentHash/ConsistentHashRing.cs) | [Solution](src/Tasks/Task63_ConsistentHash/Solution/ConsistentHashRing.cs) | Кольцо с виртуальными узлами, бинарный поиск, минимум перемещений |
| 64 | AsyncManualResetEvent | [AsyncManualResetEvent.cs](src/Tasks/Task64_AsyncEvent/AsyncManualResetEvent.cs) | [Solution](src/Tasks/Task64_AsyncEvent/Solution/AsyncManualResetEvent.cs) | `TaskCompletionSource`, `RunContinuationsAsynchronously`, отмена ожидания |

## Уровень 3 — сложные

Конкурентность и асинхронность вместе, тонкие гонки. Уровень senior-собеседования.

| # | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|
| 1 | Потокобезопасный и шардированный LRU-кэш | [LruCache.cs](src/Tasks/Task1_LruCache/LruCache.cs), [ShardedLruCache.cs](src/Tasks/Task1_LruCache/ShardedLruCache.cs) | в тех же файлах | Почему не `ConcurrentDictionary`, lock contention, шардирование |
| 3 | Rate limiter (token bucket) | [TokenBucketRateLimiter.cs](src/Tasks/Task3_RateLimiter/TokenBucketRateLimiter.cs) | [Solution](src/Tasks/Task3_RateLimiter/Solution/TokenBucketRateLimiter.cs) | `TimeProvider`, дробные токены, атомарность «проверить и списать» |
| 4 | Ограниченный параллелизм | [ParallelRunner.cs](src/Tasks/Task4_ParallelRunner/ParallelRunner.cs) | [Solution](src/Tasks/Task4_ParallelRunner/Solution/ParallelRunner.cs) | Скользящее окно, порядок результатов, отмена при ошибке, «брошенные» задачи |
| 2 | Асинхронный кэш с TTL (cache stampede) | [AsyncCache.cs](src/Tasks/Task2_AsyncCache/AsyncCache.cs) | [Solution](src/Tasks/Task2_AsyncCache/Solution/AsyncCache.cs) | Задача в словаре вместо значения, `TryUpdate`, TTL, отмена |
| 5 | Асинхронная bounded-очередь | [AsyncBoundedQueue.cs](src/Tasks/Task5_AsyncQueue/AsyncBoundedQueue.cs) | [Solution](src/Tasks/Task5_AsyncQueue/Solution/AsyncBoundedQueue.cs) | Backpressure, гонка «отмена против выдачи», `RunContinuationsAsynchronously` |

Задача 7 — упрощённая задача 2 (один ключ, без TTL). Если задача 2 идёт тяжело,
реши сначала задачу 7.

## Упорядоченные коллекции

Задачи на `SortedSet`, `SortedDictionary`, `SortedList` и `OrderedDictionary<K,V>` (.NET 9+): когда нужен порядок по ключу, как искать соседей и почему в BCL нет `Floor`/`Ceiling`. Задачи с повторяющейся идеей намеренно похожи: так закрепляется выбор коллекции.

| # | Сложность | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|---|
| 152 | лёгкая | Викторина по упорядоченным коллекциям | [CollectionsQuiz.cs](src/Tasks/Task152_CollectionsQuiz/CollectionsQuiz.cs) | [Solution](src/Tasks/Task152_CollectionsQuiz/Solution/CollectionsQuiz.cs) | `SortedSet`, `SortedDictionary`, `SortedList`, `OrderedDictionary`: дубликаты, компараторы, живое представление |
| 147 | лёгкая | Соседи в `SortedSet` (floor/ceiling) | [OrderedPoints.cs](src/Tasks/Task147_Neighbors/OrderedPoints.cs) | [Solution](src/Tasks/Task147_Neighbors/Solution/OrderedPoints.cs) | `GetViewBetween`, `Min`/`Max`, строгие и нестрогие соседи, переполнение на краях `int` |
| 151 | лёгкая | Упорядоченный словарь настроек | [OrderedMap.cs](src/Tasks/Task151_OrderedMap/OrderedMap.cs) | [Solution](src/Tasks/Task151_OrderedMap/Solution/OrderedMap.cs) | `OrderedDictionary<K,V>`: `IndexOf`, `GetAt`, `Insert`, `RemoveAt`, переименование ключа без потери позиции |
| 146 | лёгкая | LRU-кэш на `OrderedDictionary` | [OrderedLru.cs](src/Tasks/Task146_OrderedLru/OrderedLru.cs) | [Solution](src/Tasks/Task146_OrderedLru/Solution/OrderedLru.cs) | Порядок вставки как порядок свежести, `Remove` + `Add`, цена сдвига O(n) |
| 144 | лёгкая | Таблица ставок на `SortedList` | [RateTable.cs](src/Tasks/Task144_RateTable/RateTable.cs) | [Solution](src/Tasks/Task144_RateTable/Solution/RateTable.cs) | Бинарный поиск по `Keys` (floor), `IndexOfKey`, прогрессивный налог, `decimal` |
| 143 | средняя | Таблица лидеров | [Leaderboard.cs](src/Tasks/Task143_Leaderboard/Leaderboard.cs) | [Solution](src/Tasks/Task143_Leaderboard/Solution/Leaderboard.cs) | `SortedSet` с компаратором, пара «очки+имя» как ключ, обновление через старый ключ, ранг |
| 148 | средняя | Min и Max скользящего окна | [WindowRange.cs](src/Tasks/Task148_WindowRange/WindowRange.cs) | [Solution](src/Tasks/Task148_WindowRange/Solution/WindowRange.cs) | `SortedSet` как мультимножество (уникальный номер), `Min`/`Max` за O(log n), очередь + дерево |
| 150 | средняя | Очередь таймеров | [TimerQueue.cs](src/Tasks/Task150_TimerQueue/TimerQueue.cs) | [Solution](src/Tasks/Task150_TimerQueue/Solution/TimerQueue.cs) | `SortedSet` + `Dictionary` id→ключ, перенос и отмена, порядок среди равных времён |
| 145 | средняя | Календарь бронирований | [BookingCalendar.cs](src/Tasks/Task145_BookingCalendar/BookingCalendar.cs) | [Solution](src/Tasks/Task145_BookingCalendar/Solution/BookingCalendar.cs) | Интервалы без пересечений, проверка двух соседей, `GetViewBetween`, поиск свободного окна |
| 149 | средняя | Книга заявок (стакан) | [OrderBook.cs](src/Tasks/Task149_OrderBook/OrderBook.cs) | [Solution](src/Tasks/Task149_OrderBook/Solution/OrderBook.cs) | `SortedDictionary` с обратным компаратором, FIFO внутри цены, частичное исполнение |

## Найди ошибки (code review)

Заготовка здесь не пустая: это «рабочий на вид» код с дефектами. Сначала выпиши замечания, как на ревью, потом исправь код. Каждый тест ловит один дефект, в решении перечислены все замечания. Засеки 20 минут.

| # | Сложность | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|---|
| 153 | лёгкая | Отчёт по заказам | [OrderReport.cs](src/Tasks/CodeReview/Task153_OrderReport/OrderReport.cs) | [Solution](src/Tasks/CodeReview/Task153_OrderReport/Solution/OrderReport.cs) | культура, отложенный LINQ, побочные эффекты |
| 156 | лёгкая | Виджет котировок | [Dashboard.cs](src/Tasks/CodeReview/Task156_Dashboard/Dashboard.cs) | [Solution](src/Tasks/CodeReview/Task156_Dashboard/Solution/Dashboard.cs) | утечка через события, `IDisposable` |
| 157 | лёгкая | Поиск пользователей | [UserSearch.cs](src/Tasks/CodeReview/Task157_UserSearch/UserSearch.cs) | [Solution](src/Tasks/CodeReview/Task157_UserSearch/Solution/UserSearch.cs) | SQL-инъекция, приоритет `OR`, пагинация |
| 159 | лёгкая | Импорт прайса | [PriceImporter.cs](src/Tasks/CodeReview/Task159_PriceImport/PriceImporter.cs) | [Solution](src/Tasks/CodeReview/Task159_PriceImport/Solution/PriceImporter.cs) | `using`, `throw ex`, отмена |
| 160 | средняя | Сессии пользователей | [SessionStore.cs](src/Tasks/CodeReview/Task160_SessionStore/SessionStore.cs) | [Solution](src/Tasks/CodeReview/Task160_SessionStore/Solution/SessionStore.cs) | случайные токены, `TimeProvider`, коллизии ключей |
| 155 | средняя | Рассылка писем | [Newsletter.cs](src/Tasks/CodeReview/Task155_Newsletter/Newsletter.cs) | [Solution](src/Tasks/CodeReview/Task155_Newsletter/Solution/Newsletter.cs) | `async void`, параллелизм, отмена |
| 161 | средняя | Клиент API с повторами | [ApiClient.cs](src/Tasks/CodeReview/Task161_ApiClient/ApiClient.cs) | [Solution](src/Tasks/CodeReview/Task161_ApiClient/Solution/ApiClient.cs) | что повторять, backoff, идемпотентность |
| 162 | средняя | Обработчик очереди | [QueueWorker.cs](src/Tasks/CodeReview/Task162_QueueWorker/QueueWorker.cs) | [Solution](src/Tasks/CodeReview/Task162_QueueWorker/Solution/QueueWorker.cs) | ack после обработки, dead letter |
| 154 | сложная | Кэш профилей | [ProfileCache.cs](src/Tasks/CodeReview/Task154_ProfileCache/ProfileCache.cs) | [Solution](src/Tasks/CodeReview/Task154_ProfileCache/Solution/ProfileCache.cs) | stampede, отмена, инвалидация |
| 158 | сложная | Перевод денег | [TransferService.cs](src/Tasks/CodeReview/Task158_Transfer/TransferService.cs) | [Solution](src/Tasks/CodeReview/Task158_Transfer/Solution/TransferService.cs) | гонки, идемпотентность, компенсация |

## Деревья, бинарный поиск, DP, перебор

| # | Сложность | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|---|
| 163 | лёгкая | Обходы дерева | [TreeTraversal.cs](src/Tasks/Task163_TreeTraversal/TreeTraversal.cs) | [Solution](src/Tasks/Task163_TreeTraversal/Solution/TreeTraversal.cs) | DFS и BFS без рекурсии |
| 166 | лёгкая | Границы бинарного поиска | [BinarySearch.cs](src/Tasks/Task166_BinarySearch/BinarySearch.cs) | [Solution](src/Tasks/Task166_BinarySearch/Solution/BinarySearch.cs) | инварианты, переполнения |
| 164 | средняя | Дерево поиска | [SearchTree.cs](src/Tasks/Task164_SearchTree/SearchTree.cs) | [Solution](src/Tasks/Task164_SearchTree/Solution/SearchTree.cs) | валидация BST, k-й элемент, LCA |
| 165 | средняя | Сериализация дерева | [TreeCodec.cs](src/Tasks/Task165_TreeCodec/TreeCodec.cs) | [Solution](src/Tasks/Task165_TreeCodec/Solution/TreeCodec.cs) | прямой обход с метками пустых узлов |
| 167 | средняя | Сдвинутый массив | [RotatedSearch.cs](src/Tasks/Task167_RotatedSearch/RotatedSearch.cs) | [Solution](src/Tasks/Task167_RotatedSearch/Solution/RotatedSearch.cs) | бинарный поиск по половинам |
| 168 | средняя | Грузоподъёмность | [ShipCapacity.cs](src/Tasks/Task168_ShipCapacity/ShipCapacity.cs) | [Solution](src/Tasks/Task168_ShipCapacity/Solution/ShipCapacity.cs) | бинарный поиск по ответу |
| 169 | средняя | Размен монет | [CoinChange.cs](src/Tasks/Task169_CoinChange/CoinChange.cs) | [Solution](src/Tasks/Task169_CoinChange/Solution/CoinChange.cs) | DP, порядок циклов |
| 171 | средняя | Комбинаторный перебор | [Combinatorics.cs](src/Tasks/Task171_Backtracking/Combinatorics.cs) | [Solution](src/Tasks/Task171_Backtracking/Solution/Combinatorics.cs) | backtracking, дубликаты |
| 170 | сложная | DP на последовательностях | [SequenceDp.cs](src/Tasks/Task170_Sequences/SequenceDp.cs) | [Solution](src/Tasks/Task170_Sequences/Solution/SequenceDp.cs) | LIS, Левенштейн, выбор без соседних |
| 172 | сложная | Перебор на поле | [GridSearch.cs](src/Tasks/Task172_GridBacktracking/GridSearch.cs) | [Solution](src/Tasks/Task172_GridBacktracking/Solution/GridSearch.cs) | N ферзей, поиск слова |

## ASP.NET Core и EF Core

Отдельные проекты `src/WebTasks` и `tests/WebTasks.Tests`: приложение поднимается в памяти (TestServer), база — SQLite в памяти.

```
dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task176_"
```

| # | Сложность | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|---|
| 174 | лёгкая | REST на Minimal API | [ProductsApi.cs](src/WebTasks/Task174_MinimalApi/ProductsApi.cs) | [Solution](src/WebTasks/Task174_MinimalApi/Solution/ProductsApi.cs) | коды ответа, валидация, конкурентное создание |
| 175 | лёгкая | Время жизни в DI | [Registration.cs](src/WebTasks/Task175_DependencyInjection/Registration.cs) | [Solution](src/WebTasks/Task175_DependencyInjection/Solution/Registration.cs) | scoped, captive dependency |
| 173 | средняя | Middleware | [RequestMiddleware.cs](src/WebTasks/Task173_Middleware/RequestMiddleware.cs) | [Solution](src/WebTasks/Task173_Middleware/Solution/RequestMiddleware.cs) | correlation id, ProblemDetails |
| 176 | средняя | N+1 и проекции | [OrderQueries.cs](src/WebTasks/Task176_EfQueries/OrderQueries.cs) | [Solution](src/WebTasks/Task176_EfQueries/Solution/OrderQueries.cs) | один запрос, ChangeTracker |
| 178 | средняя | Keyset-пагинация | [Feed.cs](src/WebTasks/Task178_EfPagination/Feed.cs) | [Solution](src/WebTasks/Task178_EfPagination/Solution/Feed.cs) | курсор, `ExecuteUpdate` |
| 180 | средняя | Фоновый сервис | [JobWorker.cs](src/WebTasks/Task180_BackgroundJobs/JobWorker.cs) | [Solution](src/WebTasks/Task180_BackgroundJobs/Solution/JobWorker.cs) | `BackgroundService`, scope на задание |
| 177 | сложная | Конкуренция в EF Core | [Warehouse.cs](src/WebTasks/Task177_EfConcurrency/Warehouse.cs) | [Solution](src/WebTasks/Task177_EfConcurrency/Solution/Warehouse.cs) | токен версии, повтор при конфликте |
| 179 | сложная | Idempotency-Key | [IdempotencyFilter.cs](src/WebTasks/Task179_Idempotency/IdempotencyFilter.cs) | [Solution](src/WebTasks/Task179_Idempotency/Solution/IdempotencyFilter.cs) | endpoint filter, один запуск на ключ |

## Диагностика

Пять программ с заложенными проблемами (утечка, голодание пула, дедлок, CPU, GC): [src/Diagnostics](src/Diagnostics/README.md).

## Задачи с собеседований

Задачи в том виде, в каком их дают на собеседованиях: небольшой сервис с несколькими зависимостями. Задача 95 — с настоящего собеседования, остальные сделаны по её образцу. На собеседовании такие задачи обычно дают почти без условия: класс с зависимостями и пустой метод. Сигнатуру, обработку ошибок и параллельность нужно предложить самому. Поэтому в заготовке есть вопросы, которые стоит задать интервьюеру. Попробуй ответить на них, прежде чем читать требования.

Задачи отсортированы по сложности. Начинай с лёгкой.

| # | Сложность | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|---|
| 96 | лёгкая | Карточка заказа из трёх сервисов | [OrderDetailsService.cs](src/Tasks/InterviewTasks/Task96_OrderDetails/OrderDetailsService.cs) | [Solution](src/Tasks/InterviewTasks/Task96_OrderDetails/Solution/OrderDetailsService.cs) | Граф зависимостей между вызовами, запуск независимого запроса сразу, критичные и некритичные ошибки |
| 100 | лёгкая | Регистрация пользователя | [RegistrationService.cs](src/Tasks/InterviewTasks/Task100_Registration/RegistrationService.cs) | [Solution](src/Tasks/InterviewTasks/Task100_Registration/Solution/RegistrationService.cs) | Порядок побочных эффектов, гонка «проверил, потом вставил» и уникальный индекс, некритичная ошибка письма |
| 101 | лёгкая | Уведомление с запасными каналами | [NotificationRouter.cs](src/Tasks/InterviewTasks/Task101_NotificationFallback/NotificationRouter.cs) | [Solution](src/Tasks/InterviewTasks/Task101_NotificationFallback/Solution/NotificationRouter.cs) | Цепочка запасных вариантов, порядок по умолчанию при ошибке настроек, отмена против ошибки канала |
| 102 | лёгкая | Расчёт стоимости корзины | [CartPricingService.cs](src/Tasks/InterviewTasks/Task102_CartPricing/CartPricingService.cs) | [Solution](src/Tasks/InterviewTasks/Task102_CartPricing/Solution/CartPricingService.cs) | Бизнес-правила скидок, `decimal` и округление, срок купона через `TimeProvider`, два независимых запроса параллельно |
| 110 | лёгкая | Сброс пароля по ссылке | [PasswordResetService.cs](src/Tasks/InterviewTasks/Task110_PasswordReset/PasswordResetService.cs) | [Solution](src/Tasks/InterviewTasks/Task110_PasswordReset/Solution/PasswordResetService.cs) | Не раскрывать, есть ли пользователь, одноразовый токен и атомарная пометка, порядок проверок, срок через `TimeProvider` |
| 111 | лёгкая | Блокировка после неудачных входов | [LoginThrottle.cs](src/Tasks/InterviewTasks/Task111_LoginLockout/LoginThrottle.cs) | [Solution](src/Tasks/InterviewTasks/Task111_LoginLockout/Solution/LoginThrottle.cs) | Скользящее окно, состояние в памяти под `lock`, сетевой вызов вне `lock`, чистка записей |
| 112 | лёгкая | Рассылка по списку адресов | [NewsletterSender.cs](src/Tasks/InterviewTasks/Task112_Newsletter/NewsletterSender.cs) | [Solution](src/Tasks/InterviewTasks/Task112_Newsletter/Solution/NewsletterSender.cs) | Нормализация и дубли с сохранением порядка, один запрос вместо N, пачки, ошибка пачки против отмены |
| 113 | лёгкая | Сводная проверка здоровья | [HealthAggregator.cs](src/Tasks/InterviewTasks/Task113_HealthChecks/HealthAggregator.cs) | [Solution](src/Tasks/InterviewTasks/Task113_HealthChecks/Solution/HealthAggregator.cs) | Параллельные проверки с таймаутом, проверка без токена, таймаут против отмены, критичные и некритичные |
| 124 | лёгкая | Загрузка аватара | [AvatarService.cs](src/Tasks/InterviewTasks/Task124_AvatarUpload/AvatarService.cs) | [Solution](src/Tasks/InterviewTasks/Task124_AvatarUpload/Solution/AvatarService.cs) | Порядок шагов без общей транзакции, уборка нового файла при ошибке, исходное исключение важнее ошибки уборки |
| 125 | лёгкая | Отмена заказа покупателем | [OrderCancellationService.cs](src/Tasks/InterviewTasks/Task125_OrderCancellation/OrderCancellationService.cs) | [Solution](src/Tasks/InterviewTasks/Task125_OrderCancellation/Solution/OrderCancellationService.cs) | Правила по статусам, окно отмены через `TimeProvider`, «возврат, потом статус», чужой заказ как NotFound |
| 126 | лёгкая | Применение промокода | [PromoService.cs](src/Tasks/InterviewTasks/Task126_PromoCode/PromoService.cs) | [Solution](src/Tasks/InterviewTasks/Task126_PromoCode/Solution/PromoService.cs) | Порядок проверок, атомарная операция вместо «проверил, потом записал», лимит использований, скидка в `decimal` |
| 127 | лёгкая | «Вы недавно смотрели» | [RecentlyViewed.cs](src/Tasks/InterviewTasks/Task127_RecentlyViewed/RecentlyViewed.cs) | [Solution](src/Tasks/InterviewTasks/Task127_RecentlyViewed/Solution/RecentlyViewed.cs) | Список без дублей с вытеснением старых, копия наружу, один `lock`, удаление пустых записей |
| 128 | лёгкая | Выгрузка заказов в CSV | [OrderCsvExporter.cs](src/Tasks/InterviewTasks/Task128_CsvExport/OrderCsvExporter.cs) | [Solution](src/Tasks/InterviewTasks/Task128_CsvExport/Solution/OrderCsvExporter.cs) | Экранирование по RFC 4180, `InvariantCulture`, защита от CSV-инъекции, потоковая запись |
| 129 | лёгкая | Погода с запасным значением | [WeatherService.cs](src/Tasks/InterviewTasks/Task129_WeatherFallback/WeatherService.cs) | [Solution](src/Tasks/InterviewTasks/Task129_WeatherFallback/Solution/WeatherService.cs) | Таймаут, старое значение при сбое с пределом давности, таймаут против отмены, `ConcurrentDictionary` |
| 130 | лёгкая | Отзыв на товар | [ReviewService.cs](src/Tasks/InterviewTasks/Task130_ReviewSubmission/ReviewService.cs) | [Solution](src/Tasks/InterviewTasks/Task130_ReviewSubmission/Solution/ReviewService.cs) | Порядок проверок от дешёвых к дорогим, нормализация текста, гонка «проверить — записать» и уникальный индекс |
| 131 | лёгкая | Запись к врачу | [AppointmentBooking.cs](src/Tasks/InterviewTasks/Task131_AppointmentBooking/AppointmentBooking.cs) | [Solution](src/Tasks/InterviewTasks/Task131_AppointmentBooking/Solution/AppointmentBooking.cs) | Пересечение отрезков, рабочие часы и часовые пояса, сетка слотов, правило отмены |
| 133 | лёгкая | Сервис коротких ссылок | [ShortLinkService.cs](src/Tasks/InterviewTasks/Task133_ShortLinks/ShortLinkService.cs) | [Solution](src/Tasks/InterviewTasks/Task133_ShortLinks/Solution/ShortLinkService.cs) | Коллизии кодов и атомарный TryAdd, срок жизни, побочная метрика не ломает основной путь |
| 134 | лёгкая | Уведомления о снижении цены | [PriceAlertChecker.cs](src/Tasks/InterviewTasks/Task134_PriceAlerts/PriceAlertChecker.cs) | [Solution](src/Tasks/InterviewTasks/Task134_PriceAlerts/Solution/PriceAlertChecker.cs) | Один пакетный запрос цен, «уведомить, затем отметить», сбой одного не блокирует остальных, отмена |
| 135 | лёгкая | Отчёт по продажам (LINQ) | [SalesAnalyzer.cs](src/Tasks/InterviewTasks/Task135_SalesReport/SalesAnalyzer.cs) | [Solution](src/Tasks/InterviewTasks/Task135_SalesReport/Solution/SalesAnalyzer.cs) | GroupBy и Sum, устойчивая сортировка с тай-брейком, месяцы без продаж, decimal для денег |
| 136 | лёгкая | Подсказки свободных имён | [UsernameSuggester.cs](src/Tasks/InterviewTasks/Task136_UsernameSuggestions/UsernameSuggester.cs) | [Solution](src/Tasks/InterviewTasks/Task136_UsernameSuggestions/Solution/UsernameSuggester.cs) | Нормализация ввода, проверка пачками, суффикс в пределах длины, сравнение без учёта регистра |
| 137 | лёгкая | Счёт с НДС и скидкой | [InvoiceCalculator.cs](src/Tasks/InterviewTasks/Task137_InvoiceCalculator/InvoiceCalculator.cs) | [Solution](src/Tasks/InterviewTasks/Task137_InvoiceCalculator/Solution/InvoiceCalculator.cs) | decimal, округление от нуля, НДС по группам ставок против НДС по позициям, валидация |
| 95 | средняя | Обогащение событий (кэш → БД → отправка) | [UserEnricher.cs](src/Tasks/InterviewTasks/Task95_UserEnricher/UserEnricher.cs) | [Solution](src/Tasks/InterviewTasks/Task95_UserEnricher/Solution/UserEnricher.cs) | Cache-aside, дедупликация, `Parallel.ForEachAsync` с лимитом, непотокобезопасный отправитель, `WaitAsync` для отмены |
| 97 | средняя | Лучшая цена от поставщиков | [PriceAggregator.cs](src/Tasks/InterviewTasks/Task97_BestPrice/PriceAggregator.cs) | [Solution](src/Tasks/InterviewTasks/Task97_BestPrice/Solution/PriceAggregator.cs) | Таймаут на каждого поставщика, связанные токены, таймаут против отмены пользователем, поставщик, который не слушает токен |
| 98 | средняя | Импорт товаров пачками | [ProductImporter.cs](src/Tasks/InterviewTasks/Task98_BatchImport/ProductImporter.cs) | [Solution](src/Tasks/InterviewTasks/Task98_BatchImport/Solution/ProductImporter.cs) | `IAsyncEnumerable`, пачки без загрузки всего файла, валидация, повтор пачки, переиспользованный буфер |
| 103 | средняя | Резерв товара с оптимистичной блокировкой | [StockReservationService.cs](src/Tasks/InterviewTasks/Task103_StockReservation/StockReservationService.cs) | [Solution](src/Tasks/InterviewTasks/Task103_StockReservation/Solution/StockReservationService.cs) | Версии записей, перечитать при конфликте, всё-или-ничего, почему `lock` не спасает при нескольких серверах |
| 104 | средняя | Отправка вебхука с повторами | [WebhookSender.cs](src/Tasks/InterviewTasks/Task104_WebhookRetry/WebhookSender.cs) | [Solution](src/Tasks/InterviewTasks/Task104_WebhookRetry/Solution/WebhookSender.cs) | Какие HTTP-коды повторять, экспоненциальная пауза с потолком, `Retry-After`, пауза как зависимость |
| 105 | средняя | Оформление заказа (сага) | [OrderPlacementService.cs](src/Tasks/InterviewTasks/Task105_OrderSaga/OrderPlacementService.cs) | [Solution](src/Tasks/InterviewTasks/Task105_OrderSaga/Solution/OrderPlacementService.cs) | Компенсации в обратном порядке, исходное исключение через `throw;`, ошибка компенсации в лог |
| 106 | средняя | Синхронизация по страницам с контрольной точкой | [UserSync.cs](src/Tasks/InterviewTasks/Task106_CheckpointSync/UserSync.cs) | [Solution](src/Tasks/InterviewTasks/Task106_CheckpointSync/Solution/UserSync.cs) | Курсоры, «записать, потом сохранить курсор», идемпотентный upsert, защита от зацикливания |
| 114 | средняя | Идемпотентный платёж | [PaymentService.cs](src/Tasks/InterviewTasks/Task114_IdempotentPayments/PaymentService.cs) | [Solution](src/Tasks/InterviewTasks/Task114_IdempotentPayments/Solution/PaymentService.cs) | Ключ идемпотентности, сравнение содержимого, блокировка по ключу без утечки, ошибка не запоминается |
| 115 | средняя | Загрузка файла по частям с докачкой | [FileUploader.cs](src/Tasks/InterviewTasks/Task115_ChunkedUpload/FileUploader.cs) | [Solution](src/Tasks/InterviewTasks/Task115_ChunkedUpload/Solution/FileUploader.cs) | Нарезка без копирования (`Memory<byte>`), докачка, повтор части, исключение с данными для продолжения, SHA-256 |
| 116 | средняя | Слияние остатков двух складов | [StockMerger.cs](src/Tasks/InterviewTasks/Task116_StockMerge/StockMerger.cs) | [Solution](src/Tasks/InterviewTasks/Task116_StockMerge/Solution/StockMerger.cs) | Слияние двух `IAsyncEnumerable`, проверка аргументов вне итератора, `DisposeAsync` при `break`, `[EnumeratorCancellation]` |
| 117 | средняя | Поиск по шардам | [SearchService.cs](src/Tasks/InterviewTasks/Task117_ShardSearch/SearchService.cs) | [Solution](src/Tasks/InterviewTasks/Task117_ShardSearch/Solution/SearchService.cs) | Fan-out с таймаутом, частичный ответ и порог отказов, слияние топ-K с дублями и детерминированным порядком |
| 118 | средняя | Обработка событий без дублей | [OrderEventHandler.cs](src/Tasks/InterviewTasks/Task118_EventDedup/OrderEventHandler.cs) | [Solution](src/Tasks/InterviewTasks/Task118_EventDedup/Solution/OrderEventHandler.cs) | Доставка «хотя бы раз», дубли по id и устаревшие по версии, порядок шагов, чтобы уведомление не потерялось |
| 132 | средняя | Флаги функций с постепенным включением | [FeatureFlags.cs](src/Tasks/InterviewTasks/Task132_FeatureFlags/FeatureFlags.cs) | [Solution](src/Tasks/InterviewTasks/Task132_FeatureFlags/Solution/FeatureFlags.cs) | Кэш с ttl, один общий запрос на всех, отмена одного ожидающего, устаревшие данные при сбое, детерминированный хеш |
| 138 | средняя | Баллы лояльности со сроком действия | [LoyaltyLedger.cs](src/Tasks/InterviewTasks/Task138_LoyaltyPoints/LoyaltyLedger.cs) | [Solution](src/Tasks/InterviewTasks/Task138_LoyaltyPoints/Solution/LoyaltyLedger.cs) | Партии со сроком, списание сначала старых, всё-или-ничего, очистка мёртвого, атомарность под lock |
| 139 | средняя | Смена статуса заказа | [OrderWorkflow.cs](src/Tasks/InterviewTasks/Task139_OrderWorkflow/OrderWorkflow.cs) | [Solution](src/Tasks/InterviewTasks/Task139_OrderWorkflow/Solution/OrderWorkflow.cs) | Автомат переходов, оптимистичная блокировка по версии, перечитывание при конфликте, идемпотентность |
| 140 | средняя | Ожидание фоновой операции (polling) | [JobPoller.cs](src/Tasks/InterviewTasks/Task140_JobPolling/JobPoller.cs) | [Solution](src/Tasks/InterviewTasks/Task140_JobPolling/Solution/JobPoller.cs) | Экспоненциальная пауза с потолком, временные ошибки против постоянных, лимит опросов, отмена |
| 141 | средняя | Синхронизация каталога из ленты | [ProductSync.cs](src/Tasks/InterviewTasks/Task141_ProductSync/ProductSync.cs) | [Solution](src/Tasks/InterviewTasks/Task141_ProductSync/Solution/ProductSync.cs) | Курсоры, защита от зацикливания, пакетное сравнение, запись только изменённого, дубли внутри страницы |
| 142 | средняя | Очередь фоновой обработки на Channel | [WorkQueue.cs](src/Tasks/InterviewTasks/Task142_WorkQueue/WorkQueue.cs) | [Solution](src/Tasks/InterviewTasks/Task142_WorkQueue/Solution/WorkQueue.cs) | Ограниченный канал и backpressure, рабочие задачи, устойчивость к сбоям handler, штатная и быстрая остановка |
| 99 | сложная | Конвертер валют с кэшем курсов | [CurrencyConverter.cs](src/Tasks/InterviewTasks/Task99_CurrencyConverter/CurrencyConverter.cs) | [Solution](src/Tasks/InterviewTasks/Task99_CurrencyConverter/Solution/CurrencyConverter.cs) | Cache stampede, `Task` в словаре, TTL через `TimeProvider`, ошибка не кэшируется, общая загрузка и отмена одного вызывающего |
| 107 | сложная | Публикация из outbox | [OutboxPublisher.cs](src/Tasks/InterviewTasks/Task107_Outbox/OutboxPublisher.cs) | [Solution](src/Tasks/InterviewTasks/Task107_Outbox/Solution/OutboxPublisher.cs) | Порядок внутри агрегата и параллельность между агрегатами, пропуск хвоста после ошибки, пометка опубликованного при отмене |
| 108 | сложная | Пересчёт с объединением запросов | [RecalculationScheduler.cs](src/Tasks/InterviewTasks/Task108_Coalescing/RecalculationScheduler.cs) | [Solution](src/Tasks/InterviewTasks/Task108_Coalescing/Solution/RecalculationScheduler.cs) | Один пересчёт на клиента, «записаться на следующий», гонка в момент окончания, без утечки состояния |
| 109 | сложная | Фича-флаги со stale-while-revalidate | [FeatureFlags.cs](src/Tasks/InterviewTasks/Task109_StaleWhileRevalidate/FeatureFlags.cs) | [Solution](src/Tasks/InterviewTasks/Task109_StaleWhileRevalidate/Solution/FeatureFlags.cs) | Старое значение сразу и обновление в фоне, предел устаревания, ненаблюдаемые исключения фоновой задачи |
| 119 | сложная | Фоновая работа под арендой | [LeasedJobRunner.cs](src/Tasks/InterviewTasks/Task119_LeasedJob/LeasedJobRunner.cs) | [Solution](src/Tasks/InterviewTasks/Task119_LeasedJob/Solution/LeasedJobRunner.cs) | Продление в фоне, остановка работы при потере аренды, два токена, ничего не остаётся работать после возврата |
| 120 | сложная | Хеджирование запросов к репликам | [HedgedClient.cs](src/Tasks/InterviewTasks/Task120_Hedging/HedgedClient.cs) | [Solution](src/Tasks/InterviewTasks/Task120_Hedging/Solution/HedgedClient.cs) | `Task.WhenAny` по запросам и паузе, ранний переход при ошибке, отмена проигравших, `AggregateException` по порядку |
| 121 | сложная | Обновление токена без лавины | [AuthenticatedClient.cs](src/Tasks/InterviewTasks/Task121_TokenRefresh/AuthenticatedClient.cs) | [Solution](src/Tasks/InterviewTasks/Task121_TokenRefresh/Solution/AuthenticatedClient.cs) | Одно общее обновление на всех, сравнение с устаревшим токеном, синхронное завершение внутри `lock`, отмена одного ждущего |
| 122 | сложная | Изоляция клиентов (bulkhead) | [TenantBulkhead.cs](src/Tasks/InterviewTasks/Task122_TenantBulkhead/TenantBulkhead.cs) | [Solution](src/Tasks/InterviewTasks/Task122_TenantBulkhead/Solution/TenantBulkhead.cs) | Лимиты на клиента и общий, порядок захвата семафоров, атомарный учёт очереди, отмена ожидания, удаление записей |
| 123 | сложная | Счётчик с отложенной записью | [ViewCounter.cs](src/Tasks/InterviewTasks/Task123_WriteBehindCounter/ViewCounter.cs) | [Solution](src/Tasks/InterviewTasks/Task123_WriteBehindCounter/Solution/ViewCounter.cs) | Атомарная подмена словаря, возврат дельт при ошибке, одна отправка за раз, фоновая отправка без блокировки, `DisposeAsync` |

## Структура репозитория

```
src/Tasks/TaskN_Name/            заготовка задачи
src/Tasks/TaskN_Name/Solution/   решение с разбором
src/Tasks/InterviewTasks/        задачи с собеседований (та же структура)
src/Tasks/CodeReview/            код с дефектами для ревью
src/WebTasks/                    задачи по ASP.NET Core и EF Core
src/Diagnostics/                 стенд для тренировки диагностики
src/Warmup/                      вопросы-разминка
verify.sh                        проверка задач против заготовки и эталона
tests/WebTasks.Tests/            тесты веб-задач
tests/Tasks.Tests/               тесты (по файлу на задачу)
tests/Tasks.Tests/Infrastructure ручное время (ManualTimeProvider) и хелперы ожидания
```
