namespace Tasks.Task67_Events;

// ============================================================================
// Задача 67: Сигналы между потоками (ManualResetEventSlim и AutoResetEvent)
// ============================================================================
//
// Ознакомительная задача: два вида «событий» ядра синхронизации и разница
// между ними. Реализуй оба класса поверх готовых примитивов.
//
// StartGate — «стартовые ворота» (ручной сброс):
//   • сначала закрыты; Wait(timeout) ждёт открытия, true — открылись,
//     false — время вышло;
//   • Open() пропускает ВСЕХ ожидающих сразу и остаётся открытым:
//     последующие Wait проходят без ожидания;
//   • Reset() закрывает ворота снова; IsOpen — текущее состояние.
//
// Turnstile — «турникет» (автосброс):
//   • Signal() пропускает РОВНО ОДИН ожидающий поток и закрывается сам;
//   • если никто не ждал, сигнал «запоминается», но только один:
//     два Signal подряд без ожидающих = один проход, а не два;
//   • Wait(timeout) — true, если прошли, false — время вышло.
//
// Оба класса IDisposable (события ядра держат ресурсы ОС).
//
// Подумай, прежде чем писать:
//   • В каких задачах нужно «разбудить всех», а в каких — «разбудить одного»?
//   • Чем ManualResetEventSlim лучше ManualResetEvent? (подсказка: spinning)
//   • Почему два Signal подряд не равны двум проходам?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task67_"
// ============================================================================

public sealed class StartGate : IDisposable
{
    public bool IsOpen => throw new NotImplementedException();

    public void Open() => throw new NotImplementedException();

    public void Reset() => throw new NotImplementedException();

    public bool Wait(TimeSpan timeout) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}

public sealed class Turnstile : IDisposable
{
    public void Signal() => throw new NotImplementedException();

    public bool Wait(TimeSpan timeout) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}
