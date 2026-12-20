# Подготовка к собеседованию (C# / .NET)

Набор задач в формате live coding. Каждая задача — это заготовка с условием
в комментариях и `throw new NotImplementedException()`, плюс набор тестов,
которые проверяют требования из условия.

## Как работать с задачей

1. Открой файл-заготовку и прочитай условие. Сначала ответь (вслух или в
   комментарии) на вопросы из блока «Подумай, прежде чем писать».
2. Реализуй класс и запусти тесты задачи:

   ```
   dotnet test --filter "FullyQualifiedName~Task10"
   ```

3. Если застрял, в некоторых заготовках есть блок «Подсказки»: читай их по одной.
4. Готовое решение с разбором лежит рядом, в папке `Solution/` задачи.
   Чтобы прогнать тесты против эталона, поменяй в начале тестового файла
   `using Tasks.Task10_Brackets;` на `using Tasks.Task10_Brackets.Solution;`.

Задачи пронумерованы в порядке появления, а ниже упорядочены по сложности.

## Разминка

| Задача | Файл | О чём |
|---|---|---|
| Вопросы по async/await | [src/Warmup/Program.cs](src/Warmup/Program.cs) | Порядок выполнения, `.Result` и deadlock, отложенное выполнение LINQ. Ответь, не запуская, потом проверь: `dotnet run --project src/Warmup` |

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

## Структура репозитория

```
src/Tasks/TaskN_Name/            заготовка задачи
src/Tasks/TaskN_Name/Solution/   решение с разбором
src/Warmup/                      вопросы-разминка
tests/Tasks.Tests/               тесты (по файлу на задачу)
tests/Tasks.Tests/Infrastructure ручное время (ManualTimeProvider) и хелперы ожидания
```
