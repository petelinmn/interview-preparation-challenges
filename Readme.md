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

## Уровень 2 — средние

Несколько структур данных вместе или первая асинхронность. Много граничных случаев.

| # | Задача | Заготовка | Решение | Что тренирует |
|---|---|---|---|---|
| 1b | LRU-кэш (однопоточный) | [SimpleLruCache.cs](src/Tasks/Task1b_SimpleLru/SimpleLruCache.cs) | — (решено тобой) | `Dictionary` + `LinkedList`, O(1) на операцию |
| 6 | Автодополнение (Trie) | [AutocompleteTrie.cs](src/Tasks/Task6_Trie/AutocompleteTrie.cs) | [Solution](src/Tasks/Task6_Trie/Solution/AutocompleteTrie.cs) | Деревья, обход в глубину с остановкой, удаление веток |
| 8 | Множество интервалов | [IntervalSet.cs](src/Tasks/Task8_IntervalSet/IntervalSet.cs) | [Solution](src/Tasks/Task8_IntervalSet/Solution/IntervalSet.cs) | Бинарный поиск, слияние и вырезание, полуоткрытые интервалы |
| 7 | AsyncLazy | [AsyncLazy.cs](src/Tasks/Task7_AsyncLazy/AsyncLazy.cs) | [Solution](src/Tasks/Task7_AsyncLazy/Solution/AsyncLazy.cs) | `TaskCompletionSource`, ошибка не кэшируется, отмена ожидания |
| 9 | Асинхронный lock по ключу | [KeyedAsyncLock.cs](src/Tasks/Task9_KeyedLock/KeyedAsyncLock.cs) | [Solution](src/Tasks/Task9_KeyedLock/Solution/KeyedAsyncLock.cs) | `SemaphoreSlim`, счётчик ссылок, утечка ключей, гонка при удалении |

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
