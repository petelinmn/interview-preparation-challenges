namespace Tasks.Task18_PingPong.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 18. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Крутиться в while — жечь ядро процессора, да ещё без гарантии, что
// изменение флага вообще станет видно.
//
// lock принадлежит потоку, а после await продолжение может выполниться на
// другом. SemaphoreSlim не имеет владельца: один участник ждёт, другой
// освобождает. Это и нужно для передачи хода.
//
// Начальные значения задают, кто ходит первым: у ping — 1, у pong — 0.
//
// SemaphoreSlim.Dispose здесь не нужен: AvailableWaitHandle не используется.
// ============================================================================

public sealed class PingPong
{
    private readonly int _rounds;
    private readonly SemaphoreSlim _pingTurn = new(1);
    private readonly SemaphoreSlim _pongTurn = new(0);

    public PingPong(int rounds)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(rounds);
        _rounds = rounds;
    }

    public Task PingAsync(Action print, CancellationToken cancellationToken = default) =>
        RunAsync(print, _pingTurn, _pongTurn, cancellationToken);

    public Task PongAsync(Action print, CancellationToken cancellationToken = default) =>
        RunAsync(print, _pongTurn, _pingTurn, cancellationToken);

    private async Task RunAsync(Action print, SemaphoreSlim mine, SemaphoreSlim other, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(print);

        for (var i = 0; i < _rounds; i++)
        {
            await mine.WaitAsync(token);
            print();
            other.Release();
        }
    }
}
