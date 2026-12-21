namespace Tasks.Task67_Events.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 67. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Два вида событий:
//   • ManualResetEvent(Slim)  — «ворота»: Set открывает для ВСЕХ и остаются
//     открытыми, пока кто-то не вызовет Reset. Подходит для «инициализация
//     завершена», «стартуем одновременно», «приложение останавливается».
//   • AutoResetEvent — «турникет»: Set пропускает ОДИН ожидающий поток и
//     сразу закрывается. Подходит для «передай эстафету одному потоку».
//
// Автосброс не считает сигналы: событие либо подано, либо нет. Два Set
// подряд без ожидающих — это всё равно «подано». Нужен счёт — берите
// SemaphoreSlim (задача 66).
//
// ManualResetEventSlim сначала немного крутится в цикле (spin) и только потом
// отдаёт поток ядру: если ждать недолго, это дешевле. У AutoResetEvent
// такого «лёгкого» аналога в .NET нет, он всегда обращается к ядру ОС.
//
// События держат дескрипторы ОС (ManualResetEventSlim — лишь при ожидании
// на WaitHandle), поэтому классы IDisposable.
// ============================================================================

public sealed class StartGate : IDisposable
{
    private readonly ManualResetEventSlim _event = new(initialState: false);

    public bool IsOpen => _event.IsSet;

    public void Open() => _event.Set();

    public void Reset() => _event.Reset();

    public bool Wait(TimeSpan timeout) => _event.Wait(timeout);

    public void Dispose() => _event.Dispose();
}

public sealed class Turnstile : IDisposable
{
    private readonly AutoResetEvent _event = new(initialState: false);

    public void Signal() => _event.Set();

    public bool Wait(TimeSpan timeout) => _event.WaitOne(timeout);

    public void Dispose() => _event.Dispose();
}
