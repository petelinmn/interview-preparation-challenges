namespace Tasks.CodeReview.Task156_Dashboard.Solution;

// Замечания к исходному коду:
//   1. -= с новой лямбдой ничего не отписывает: это другой делегат. Издатель
//      держит ссылку на подписчика, отсюда утечка.
//   2. Повторный Start подписывает ещё раз.
//   3. History растёт без ограничения.
//   4. IReadOnlyList поверх List можно привести обратно к List и изменить;
//      к тому же перечисление упадёт, если придёт новое значение.

public sealed class PriceFeed
{
    public event EventHandler<decimal>? PriceChanged;

    public int SubscriberCount => PriceChanged?.GetInvocationList().Length ?? 0;

    public void Publish(decimal price) => PriceChanged?.Invoke(this, price);
}

public sealed class Dashboard(PriceFeed feed) : IDisposable
{
    public const int Capacity = 100;

    private readonly Queue<decimal> _history = new();
    private bool _started;
    private bool _disposed;

    public IReadOnlyList<decimal> History => _history.ToArray();

    public void Start()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_started) return;
        _started = true;
        feed.PriceChanged += OnPrice;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        feed.PriceChanged -= OnPrice;
    }

    private void OnPrice(object? sender, decimal price)
    {
        _history.Enqueue(price);
        if (_history.Count > Capacity) _history.Dequeue();
    }
}
