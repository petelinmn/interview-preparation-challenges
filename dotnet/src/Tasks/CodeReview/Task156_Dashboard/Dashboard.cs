namespace Tasks.CodeReview.Task156_Dashboard;

// ============================================================================
// Задача 156 (code review): виджет котировок и утечка памяти
// ============================================================================
//
// PriceFeed живёт всё время работы приложения, Dashboard создаётся на каждое
// открытие экрана. Память растёт и не освобождается.
//
// Что должен делать Dashboard:
//   • Start() подписывается на котировки; повторный Start ничего не меняет.
//   • Dispose() отписывается; повторный Dispose безопасен, Start после
//     Dispose -> ObjectDisposedException.
//   • History хранит только последние Capacity значений.
//   • History — снимок: вызывающий не может изменить состояние виджета.
//
// PriceFeed менять не нужно.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task156_"
// ============================================================================

public sealed class PriceFeed
{
    public event EventHandler<decimal>? PriceChanged;

    public int SubscriberCount => PriceChanged?.GetInvocationList().Length ?? 0;

    public void Publish(decimal price) => PriceChanged?.Invoke(this, price);
}

public sealed class Dashboard(PriceFeed feed) : IDisposable
{
    public const int Capacity = 100;

    private readonly List<decimal> _history = new();

    public IReadOnlyList<decimal> History => _history;

    public void Start()
    {
        feed.PriceChanged += (_, price) => _history.Add(price);
    }

    public void Dispose()
    {
        feed.PriceChanged -= (_, price) => _history.Add(price);
    }
}
