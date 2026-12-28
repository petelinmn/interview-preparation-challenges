using System.Text.RegularExpressions;

namespace Diagnostics;

// СПОЙЛЕРЫ. Открывай после того, как нашёл причину инструментами.

internal static class Scenarios
{
    // 1. Утечка памяти: статическое событие держит всех подписчиков.
    private static event Action? SettingsChanged;

    private sealed class ReportSession
    {
        private readonly byte[] _buffer = new byte[100_000];

        public ReportSession() => SettingsChanged += Reload;

        private void Reload() => _buffer[0]++;
    }

    public static async Task One(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            _ = new ReportSession();
            await Task.Delay(20, token);
        }

        SettingsChanged?.Invoke();
    }

    // 2. Голодание пула потоков: sync-over-async под нагрузкой.
    public static Task Two(CancellationToken token)
    {
        var received = 0;
        var served = 0;

        // «Сеть»: запросы приходят с постоянной скоростью из своего потока.
        new Thread(() =>
        {
            for (var tick = 1; !token.IsCancellationRequested; tick++)
            {
                for (var i = 0; i < RequestsPerTick; i++)
                {
                    Interlocked.Increment(ref received);
                    _ = Task.Run(() =>
                    {
                        Task.Delay(500, token).Wait(token);
                        Interlocked.Increment(ref served);
                    }, token);
                }

                Thread.Sleep(100);
                if (tick % 10 == 0)
                    Console.WriteLine($"получено: {received}, обработано: {Volatile.Read(ref served)}");
            }
        })
        { IsBackground = true }.Start();

        return Task.Delay(Timeout.Infinite, token);
    }

    private const int RequestsPerTick = 30;

    // 3. Взаимная блокировка: замки берутся в разном порядке.
    public static Task Three(CancellationToken token)
    {
        var accounts = new object();
        var journal = new object();
        using var barrier = new Barrier(2);

        Thread Start(string name, object first, object second)
        {
            var thread = new Thread(() =>
            {
                lock (first)
                {
                    barrier.SignalAndWait();
                    lock (second) Console.WriteLine($"{name}: готово");
                }
            })
            { Name = name, IsBackground = true };
            thread.Start();
            return thread;
        }

        var transfer = Start("transfer", accounts, journal);
        var audit = Start("audit", journal, accounts);
        transfer.Join(100);
        audit.Join(100);
        return Task.Delay(Timeout.Infinite, token);
    }

    // 4. Высокая загрузка CPU: катастрофический backtracking в регулярке.
    public static Task Four(CancellationToken token)
    {
        var emailLike = new Regex(@"^(\w+\s?)*$");
        var input = new string('a', 40) + "!";

        return Task.Run(() =>
        {
            while (!token.IsCancellationRequested)
                emailLike.IsMatch(input);
        }, token);
    }

    // 5. Давление на GC: конкатенация строк в цикле, крупные объекты в LOH.
    public static async Task Five(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            var csv = "";
            for (var i = 0; i < 3_000; i++)
                csv += $"{i};значение;\n";

            if (csv.Length == 0) return;
            await Task.Delay(1, token);
        }
    }
}
