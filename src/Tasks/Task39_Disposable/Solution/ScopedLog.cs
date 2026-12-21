using System.Text;

namespace Tasks.Task39_Disposable.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 39. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// "using var x = ...;" компилируется в try { ... } finally { x.Dispose(); },
// поэтому Dispose вызывается и при исключении, и при return.
//
// Сборщик мусора освобождает только память. Файлы, сокеты, блокировки,
// подключения к БД — неуправляемые ресурсы, их закрывает Dispose.
//
// Dispose должен быть идемпотентным: using, финализатор и ручной вызов могут
// сработать подряд. Здесь это флаг _disposed.
//
// StreamReader по умолчанию закрывает базовый поток при Dispose. Параметр
// leaveOpen: true оставляет его открытым. Правило: ресурс закрывает тот,
// кто его создал.
//
// Если в классе нет неуправляемых ресурсов и он sealed, финализатор и
// "Dispose(bool)" не нужны.
// ============================================================================

public sealed class ScopedLog : IDisposable
{
    private readonly IList<string> _log;
    private readonly string _name;
    private bool _disposed;

    public ScopedLog(IList<string> log, string name)
    {
        ArgumentNullException.ThrowIfNull(log);
        ArgumentNullException.ThrowIfNull(name);

        _log = log;
        _name = name;
        _log.Add($"enter {name}");
    }

    public void Dispose()
    {
        if (_disposed) return;

        _disposed = true;
        _log.Add($"exit {_name}");
    }
}

public static class Scopes
{
    public static void RunWithLog(IList<string> log, string name, Action action)
    {
        ArgumentNullException.ThrowIfNull(action);

        using var scope = new ScopedLog(log, name);
        action();
    }

    public static int CountLines(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, bufferSize: 1024, leaveOpen: true);
        var count = 0;
        while (reader.ReadLine() is not null) count++;
        return count;
    }
}
