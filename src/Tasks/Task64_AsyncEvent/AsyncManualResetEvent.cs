namespace Tasks.Task64_AsyncEvent;

// ============================================================================
// Задача 64: AsyncManualResetEvent
// ============================================================================
//
// Асинхронный аналог ManualResetEvent: одни задачи ждут сигнала через await
// (не блокируя потоки), другая подаёт сигнал. Пока событие "установлено",
// ожидание завершается сразу.
//
// Требования:
//   1. new AsyncManualResetEvent(initialState = false); IsSet показывает
//      состояние.
//   2. WaitAsync(ct): если событие установлено — возвращает завершённую задачу
//      (токен не проверяется). Иначе — задача, которая завершится при Set().
//   3. Set() — установить событие и ОДНОВРЕМЕННО освободить ВСЕХ ожидающих.
//      Повторный Set ничего не меняет.
//   4. Reset() — сбросить: следующие WaitAsync снова будут ждать. На уже
//      освобождённых ожидающих Reset не влияет.
//   5. Отмена токена прерывает ожидание ТОЛЬКО этого вызова
//      (OperationCanceledException); остальные ожидающие не затронуты.
//   6. Продолжения ожидающих (код после await) не выполняются внутри Set(),
//      в потоке вызывающего: Set не должен зависеть от чужого кода.
//   7. Потокобезопасность.
//
// Подумай, прежде чем писать:
//   • Какой готовый тип .NET представляет "будущее завершение, которое
//     выставляет кто-то снаружи"? (TaskCompletionSource.)
//   • Что делать при Reset: пересоздать источник? Когда именно?
//   • Чем отличается этот тип от SemaphoreSlim и от AutoResetEvent?
//   • Какая опция TaskCreationOptions отвечает за п. 6?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task64_"
// ============================================================================

public sealed class AsyncManualResetEvent
{
    public AsyncManualResetEvent(bool initialState = false) => throw new NotImplementedException();

    public bool IsSet => throw new NotImplementedException();

    public void Set() => throw new NotImplementedException();

    public void Reset() => throw new NotImplementedException();

    public Task WaitAsync(CancellationToken cancellationToken = default) => throw new NotImplementedException();
}
