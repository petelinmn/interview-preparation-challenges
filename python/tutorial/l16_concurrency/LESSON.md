# Урок 16. Потоки и `asyncio`

Время: ~60 минут. Примеры: [test_demo.py](test_demo.py) (`-k l16_concurrency.test_demo -v`), упражнения: [stub.py](stub.py).

## C# → Python

| C# | Python |
|---|---|
| `new Thread(...)`, `Thread.Join` | `threading.Thread(target=f, args=(...))`, `.start()`, `.join()` |
| `lock (obj)`, `Monitor` | `threading.Lock()` и `with lock:` (`RLock` — реентерабельный) |
| `ManualResetEvent` | `threading.Event` (`set`, `wait(timeout)`, `is_set`) |
| `BlockingCollection<T>`, `Channel<T>` (потоки) | `queue.Queue` (`put`, `get`, `get_nowait`, `task_done`, `join`) |
| `ThreadPool`, `Parallel.ForEach` | `concurrent.futures.ThreadPoolExecutor` (I/O), `ProcessPoolExecutor` (CPU) |
| `Task<T>`, `Task.Run` | `Future` (`submit`), корутина + `asyncio.create_task` |
| `async`/`await` | `async def`/`await` — те же слова, другая модель выполнения |
| `Task.WhenAll` | `await asyncio.gather(...)` или `asyncio.TaskGroup` |
| `Task.WhenAny` | `asyncio.wait(..., return_when=FIRST_COMPLETED)`, `asyncio.as_completed` |
| `Task.Delay` | `await asyncio.sleep(s)` |
| `SemaphoreSlim` | `asyncio.Semaphore` (асинхронная) / `threading.Semaphore` |
| `CancellationToken` | `task.cancel()` → в задаче `asyncio.CancelledError` |
| `Task.WaitAsync(timeout)` | `await asyncio.wait_for(coro, s)` или `async with asyncio.timeout(s):` |
| `Task.Run(() => blocking())` | `await asyncio.to_thread(blocking)` |
| `IAsyncEnumerable<T>`, `await foreach` | `async def` с `yield`, `async for` |

## Главное

**GIL.** В CPython одновременно исполняет байткод только один поток. Следствия: потоки **не ускоряют** вычисления (CPU-bound), но хорошо работают для **ожидания** (сеть, диск, `sleep`: GIL на ожидании отпускается). Для CPU — `multiprocessing` / `ProcessPoolExecutor` (в Windows запускайте под `if __name__ == "__main__":`). Свободные от GIL сборки 3.13+ пока экспериментальны.

**Гонки данных остаются.** `counter += 1` — это чтение, сложение и запись; потоки могут вклиниться между ними. Защищай общее состояние `Lock` или передавай данные через `queue.Queue`. Исключение в потоке **не** попадает в основной поток: `Thread` его печатает и умирает; `Future.result()` в executor-е перебрасывает исключение — удобнее.

**`ThreadPoolExecutor`:** `with ThreadPoolExecutor(max_workers=4) as ex:`; `ex.map(fn, items)` сохраняет порядок входа и перебрасывает первое исключение при чтении результата; `ex.submit(fn, *a)` даёт `Future`; `as_completed(futures)` отдаёт по мере готовности. Выход из `with` ждёт завершения всех задач.

**`asyncio` — кооперативная многозадачность в ОДНОМ потоке.** Переключение происходит только на `await`. Поэтому:
* блокирующий вызов (`time.sleep`, `requests.get`, тяжёлый цикл) **замораживает весь цикл событий**; используй `await asyncio.sleep`, асинхронные библиотеки или `await asyncio.to_thread(...)`;
* `await` не вызывает параллелизм сам по себе: `await a(); await b()` идут последовательно, для одновременного запуска нужны `gather` / `create_task` / `TaskGroup`;
* корутину, которую не `await`-нули, Python не выполняет (предупреждение «coroutine ... was never awaited»);
* `asyncio.run(main())` вызывают один раз на верхнем уровне; в тестах — `unittest.IsolatedAsyncioTestCase`;
* задачу из `create_task` храни в переменной: без ссылки сборщик мусора может её удалить на середине.

**Отмена — исключение.** `task.cancel()` бросает в задачу `CancelledError` на ближайшем `await`; не глотай его (`except Exception` его не ловит, а `except BaseException` — ловит), в `finally` освобождай ресурсы. Ожидание отменённой задачи поднимает `CancelledError`.

**`gather` против `TaskGroup` (3.11+).** `gather` при первой ошибке отдаёт её, но остальные задачи продолжают жить. `TaskGroup` при ошибке отменяет «братьев» и собирает ошибки в `ExceptionGroup`; ловить такие группы нужно `except*`.

**Ограничение конкурентности:** `asyncio.Semaphore(n)` + `async with sem:`.

## Упражнения

В [stub.py](stub.py): потоки — `parallel_map`, `SafeCounter`, `threaded_pipeline`; `asyncio` — `gather_limited`, `first_success`, `with_timeout`, `worker_pool`, `countdown_async`, `collect`. Тесты проверяют параллельность без привязки к часам: на `threading.Barrier`, подсчёте одновременно работающих задач и паузах по 10–50 мс. Эталон: `SOLUTION=1 ... -k l16_concurrency`.
