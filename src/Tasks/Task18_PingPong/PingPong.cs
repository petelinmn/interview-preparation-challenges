namespace Tasks.Task18_PingPong;

// ============================================================================
// Задача 18: Ping-Pong — строгое чередование двух потоков
// ============================================================================
//
// Контекст. Классика собеседований ("Print FooBar Alternately"). Два
// независимых исполнителя должны печатать строго по очереди.
//
// Требования:
//   1. PingAsync вызывает print rounds раз, PongAsync — тоже rounds раз.
//   2. Порядок всегда ping, pong, ping, pong... — даже если PongAsync вызван
//      раньше PingAsync.
//   3. Ожидание асинхронное: PongAsync, вызванный первым, сразу возвращает
//      незавершённую задачу и не блокирует поток.
//   4. Отмена cancellationToken прерывает ожидание (OperationCanceledException).
//   5. rounds < 0 -> ArgumentOutOfRangeException; print == null ->
//      ArgumentNullException.
//   6. Каждый из двух методов вызывается один раз на экземпляр.
//
// Подумай, прежде чем писать:
//   • Почему "while (!_myTurn) { }" — плохая идея?
//   • Почему нельзя использовать lock вокруг await?
//   • Чем SemaphoreSlim отличается от lock: кто может его освободить?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task18"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Два SemaphoreSlim: "очередь ping" и "очередь pong".
//   2. Каждый ждёт свой семафор, а после печати освобождает чужой.
// ============================================================================

public sealed class PingPong
{
    public PingPong(int rounds)
    {
        throw new NotImplementedException();
    }

    public Task PingAsync(Action print, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();

    public Task PongAsync(Action print, CancellationToken cancellationToken = default) =>
        throw new NotImplementedException();
}
