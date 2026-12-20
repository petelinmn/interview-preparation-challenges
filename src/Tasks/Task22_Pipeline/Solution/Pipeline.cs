using System.Runtime.ExceptionServices;
using System.Threading.Channels;

namespace Tasks.Task22_Pipeline.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 22. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Ограниченный канал заставляет WriteAsync ждать свободного места — это и есть
// backpressure. Неограниченный при медленном потребителе растёт без конца.
//
// Complete входного канала делает producer (он один). Выходной закрывается,
// когда закончили ВСЕ workers, а не первый из них.
//
// Если workers упали, producer навсегда повиснет на полном канале. Поэтому
// любая ошибка отменяет общий токен, на котором висят все ожидания.
//
// Запоминаем именно первую ошибку: остальные стадии после отмены падают с
// OperationCanceledException, и он не должен заслонить причину.
//
// ExceptionDispatchInfo.Throw перебрасывает исключение, сохраняя стек.
// ============================================================================

public static class Pipeline
{
    public static async Task RunAsync<TIn, TOut>(
        IEnumerable<TIn> source,
        Func<TIn, CancellationToken, Task<TOut>> transform,
        Func<TOut, CancellationToken, Task> consume,
        int workers,
        int capacity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(transform);
        ArgumentNullException.ThrowIfNull(consume);
        ArgumentOutOfRangeException.ThrowIfLessThan(workers, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        cancellationToken.ThrowIfCancellationRequested();

        using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = cts.Token;
        var input = Channel.CreateBounded<TIn>(capacity);
        var output = Channel.CreateBounded<TOut>(capacity);
        Exception? firstError = null;

        Task Stage(Func<Task> body) => Task.Run(async () =>
        {
            try
            {
                await body();
            }
            catch (Exception e)
            {
                if (Interlocked.CompareExchange(ref firstError, e, null) is null)
                    cts.Cancel();
            }
        });

        var producer = Stage(async () =>
        {
            foreach (var item in source)
                await input.Writer.WriteAsync(item, token);
            input.Writer.Complete();
        });

        var transformers = Enumerable.Range(0, workers).Select(_ => Stage(async () =>
        {
            await foreach (var item in input.Reader.ReadAllAsync(token))
                await output.Writer.WriteAsync(await transform(item, token), token);
        })).ToArray();

        var consumer = Stage(async () =>
        {
            await foreach (var result in output.Reader.ReadAllAsync(token))
                await consume(result, token);
        });

        await Task.WhenAll(transformers);
        output.Writer.Complete();
        await Task.WhenAll(producer, consumer);

        cancellationToken.ThrowIfCancellationRequested();
        if (firstError is not null)
            ExceptionDispatchInfo.Throw(firstError);
    }
}
