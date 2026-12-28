using Diagnostics;

// Стенд для тренировки диагностики. Инструкция и разборы: README.md.
// Не читай Scenarios.cs, пока не найдёшь причину инструментами.

var scenarios = new Dictionary<string, Func<CancellationToken, Task>>
{
    ["1"] = Scenarios.One,
    ["2"] = Scenarios.Two,
    ["3"] = Scenarios.Three,
    ["4"] = Scenarios.Four,
    ["5"] = Scenarios.Five,
};

if (args.Length == 0 || !scenarios.TryGetValue(args[0], out var scenario))
{
    Console.WriteLine("Использование: dotnet run -c Release --project src/Diagnostics -- <1..5>");
    return 1;
}

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    stop.Cancel();
};

Console.WriteLine($"PID {Environment.ProcessId}. Сценарий {args[0]} запущен, Ctrl+C — выход.");
try
{
    await scenario(stop.Token).WaitAsync(stop.Token);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
}

return 0;
