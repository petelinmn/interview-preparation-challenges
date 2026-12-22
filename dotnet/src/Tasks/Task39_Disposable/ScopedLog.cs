namespace Tasks.Task39_Disposable;

// ============================================================================
// Задача 39: IDisposable и using
// ============================================================================
//
// Ознакомительная задача: паттерн Dispose, using-объявление, finally,
// владение потоком (leaveOpen).
//
// Требования:
//   1. new ScopedLog(log, name) сразу добавляет в log строку "enter <name>",
//      а Dispose — "exit <name>". Повторный Dispose ничего не добавляет.
//   2. Scopes.RunWithLog(log, name, action) выполняет action внутри такой
//      области. "exit" записывается и тогда, когда action бросил исключение;
//      исключение при этом пролетает наружу без изменений.
//   3. Scopes.CountLines(stream) — число строк в текстовом потоке (UTF-8).
//      Читать нужно через StreamReader, но ПОТОК после метода должен остаться
//      открытым: им владеет вызывающий.
//      "a\nb\r\nc" -> 3, "a\n" -> 1, "" -> 0.
//   4. null-аргументы -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Во что компилируется using? Что происходит, если внутри исключение?
//   • Зачем нужен IDisposable, если есть сборщик мусора? Что он НЕ освобождает?
//   • Почему Dispose должен быть идемпотентным (безопасным при повторе)?
//   • Что делает StreamReader.Dispose с потоком под ним по умолчанию?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task39_"
// ============================================================================

public sealed class ScopedLog : IDisposable
{
    public ScopedLog(IList<string> log, string name) => throw new NotImplementedException();

    public void Dispose() => throw new NotImplementedException();
}

public static class Scopes
{
    public static void RunWithLog(IList<string> log, string name, Action action) =>
        throw new NotImplementedException();

    public static int CountLines(Stream stream) => throw new NotImplementedException();
}
