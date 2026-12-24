using System.Threading.Channels;

namespace Tasks.InterviewTasks.Task142_WorkQueue.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 142. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Потеря элементов при остановке допустима? Если нет — очередь должна
//     быть персистентной (брокер, таблица), а не в памяти.
//   • Нужны ли повторы и «ядовитые» сообщения (dead letter)?
//
// Разбор.
//   • Channel<T> — готовая асинхронная очередь «производитель-потребитель».
//     Ограниченный канал в режиме Wait приостанавливает отправителя, когда
//     обработчики не успевают: это и есть backpressure.
//   • Обработчики. N задач читают один канал; каждый элемент достанется
//     ровно одному читателю. Ограничение параллелизма — само число задач.
//   • Устойчивость. try/catch внутри цикла: исключение handler'а — проблема
//     одного элемента, а не обработчика. Без catch задача завершилась бы,
//     и очередь потеряла бы одного обработчика навсегда.
//   • Отмена при быстрой остановке. Исключение отмены внутри handler'а не
//     считается его сбоем: его вызвала наша остановка.
//   • Штатная остановка. writer.Complete() запрещает запись, но читатели
//     дочитывают то, что осталось, и выходят. Поэтому достаточно дождаться
//     задач-обработчиков.
//   • Запись после Complete бросает ChannelClosedException (наследник
//     InvalidOperationException).
//
// Что обычно спрашивают дальше:
//   • Как сделать приоритеты или несколько очередей?
//   • Как интегрировать в BackgroundService и корректно останавливать хост?
// ============================================================================

public sealed class WorkQueue<T> : IAsyncDisposable
{
    private readonly Channel<T> _channel;
    private readonly Func<T, CancellationToken, Task> _handler;
    private readonly Action<T, Exception>? _onError;
    private readonly CancellationTokenSource _stop = new();
    private readonly Task[] _workers;
    private int _processed;
    private int _failed;

    public WorkQueue(
        int workerCount,
        int capacity,
        Func<T, CancellationToken, Task> handler,
        Action<T, Exception>? onError = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(workerCount, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        _handler = handler ?? throw new ArgumentNullException(nameof(handler));
        _onError = onError;

        _channel = Channel.CreateBounded<T>(new BoundedChannelOptions(capacity)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = false,
            SingleWriter = false,
        });

        _workers = Enumerable.Range(0, workerCount)
            .Select(_ => Task.Run(WorkAsync))
            .ToArray();
    }

    public int Processed => Volatile.Read(ref _processed);

    public int Failed => Volatile.Read(ref _failed);

    public ValueTask EnqueueAsync(T item, CancellationToken ct = default)
    {
        return _channel.Writer.WriteAsync(item, ct);
    }

    public async Task CompleteAsync()
    {
        _channel.Writer.TryComplete();
        await Task.WhenAll(_workers);
    }

    public async ValueTask DisposeAsync()
    {
        _channel.Writer.TryComplete();
        await _stop.CancelAsync();
        await Task.WhenAll(_workers);
    }

    private async Task WorkAsync()
    {
        try
        {
            await foreach (var item in _channel.Reader.ReadAllAsync(_stop.Token))
            {
                try
                {
                    await _handler(item, _stop.Token);
                    Interlocked.Increment(ref _processed);
                }
                catch (OperationCanceledException) when (_stop.IsCancellationRequested)
                {
                    return;
                }
                catch (Exception ex)
                {
                    Interlocked.Increment(ref _failed);
                    try
                    {
                        _onError?.Invoke(item, ex);
                    }
                    catch (Exception)
                    {
                        // сбой обработчика ошибок не должен убить рабочую задачу
                    }
                }
            }
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            // быстрая остановка
        }
    }
}
