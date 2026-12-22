using Tasks.InterviewTasks.Task103_StockReservation;

namespace Tasks.Tests;

public class Task103_StockReservationServiceTests
{
    private const int TimeoutMs = 10_000;

    /// <summary>Склад в памяти с настоящей проверкой версий.</summary>
    private sealed class InMemoryStock : IStockRepository
    {
        private readonly object _gate = new();
        private readonly Dictionary<string, StockItem> _items = new();

        public int GetCalls;
        public int SaveCalls;
        public List<IReadOnlyCollection<string>> Requests { get; } = [];
        public List<IReadOnlyList<StockItem>> Saved { get; } = [];

        /// <summary>Вызывается между Get и Save — имитация чужого изменения.</summary>
        public Action? BeforeSave { get; set; }
        public Exception? GetError { get; set; }
        public Exception? SaveError { get; set; }

        public InMemoryStock(params (string Sku, int Available)[] items)
        {
            foreach (var (sku, available) in items)
                _items[sku] = new StockItem(sku, available, 1);
        }

        public int Available(string sku) { lock (_gate) return _items[sku].Available; }

        public void ChangeBehindTheScenes(string sku, int available)
        {
            lock (_gate)
            {
                var item = _items[sku];
                _items[sku] = item with { Available = available, Version = item.Version + 1 };
            }
        }

        public async Task<IReadOnlyDictionary<string, StockItem>> Get(IReadOnlyCollection<string> skus)
        {
            await Task.Yield();
            Interlocked.Increment(ref GetCalls);
            if (GetError is not null) throw GetError;
            lock (_gate)
            {
                Requests.Add(skus.ToList());
                return skus.Where(_items.ContainsKey).Distinct().ToDictionary(s => s, s => _items[s]);
            }
        }

        public async Task Save(IReadOnlyList<StockItem> changed)
        {
            await Task.Yield();
            Interlocked.Increment(ref SaveCalls);
            BeforeSave?.Invoke();
            if (SaveError is not null) throw SaveError;
            lock (_gate)
            {
                if (changed.Any(c => _items[c.Sku].Version != c.Version))
                    throw new ConcurrencyException();

                foreach (var c in changed)
                    _items[c.Sku] = c with { Version = c.Version + 1 };
                Saved.Add(changed.ToList());
            }
        }
    }

    private static ReservationLine L(string sku, int qty) => new(sku, qty);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new StockReservationService(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new StockReservationService(new InMemoryStock(), 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task InvalidLines_Throw_NoCalls()
    {
        var stock = new InMemoryStock(("A", 10));
        var service = new StockReservationService(stock);

        await Assert.ThrowsAsync<ArgumentNullException>(() => service.ReserveAsync(null!));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.ReserveAsync([L("A", 1), L("A", 0)]));
        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.ReserveAsync([L("A", -2)]));
        Assert.Equal(0, stock.GetCalls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Empty_IsReserved_NoCalls()
    {
        var stock = new InMemoryStock(("A", 10));

        var result = await new StockReservationService(stock).ReserveAsync([]);

        Assert.Equal(ReservationStatus.Reserved, result.Status);
        Assert.Equal(0, stock.GetCalls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Reserves_SumsDuplicateLines_SingleGetAndSave()
    {
        var stock = new InMemoryStock(("A", 10), ("B", 5));

        var result = await new StockReservationService(stock).ReserveAsync([L("A", 2), L("B", 5), L("A", 3)]);

        Assert.Equal(ReservationStatus.Reserved, result.Status);
        Assert.Empty(result.ProblemSkus);
        Assert.Equal(5, stock.Available("A"));
        Assert.Equal(0, stock.Available("B"));
        Assert.Equal(1, stock.GetCalls);
        Assert.Equal(1, stock.SaveCalls);
        Assert.Equal(["A", "B"], stock.Requests[0].OrderBy(s => s));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Save_GetsReadVersion_AndNewAvailable()
    {
        var stock = new InMemoryStock(("A", 10));

        await new StockReservationService(stock).ReserveAsync([L("A", 4)]);

        Assert.Equal([new StockItem("A", 6, 1)], stock.Saved[0]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnknownSku_NothingSaved()
    {
        var stock = new InMemoryStock(("A", 10));

        var result = await new StockReservationService(stock).ReserveAsync([L("X", 1), L("A", 100), L("Y", 1), L("X", 1)]);

        Assert.Equal(ReservationStatus.UnknownSku, result.Status);
        Assert.Equal(["X", "Y"], result.ProblemSkus);
        Assert.Equal(0, stock.SaveCalls);
        Assert.Equal(10, stock.Available("A"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OutOfStock_IsAllOrNothing()
    {
        var stock = new InMemoryStock(("A", 10), ("B", 1), ("C", 0));

        var result = await new StockReservationService(stock).ReserveAsync([L("C", 1), L("A", 5), L("B", 1), L("B", 1)]);

        Assert.Equal(ReservationStatus.OutOfStock, result.Status);
        Assert.Equal(["C", "B"], result.ProblemSkus);
        Assert.Equal(0, stock.SaveCalls);
        Assert.Equal(10, stock.Available("A"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Conflict_RereadsAndSucceeds()
    {
        var stock = new InMemoryStock(("A", 10));
        var once = true;
        stock.BeforeSave = () =>
        {
            if (!once) return;
            once = false;
            stock.ChangeBehindTheScenes("A", 7); // кто-то купил 3 штуки
        };

        var result = await new StockReservationService(stock).ReserveAsync([L("A", 2)]);

        Assert.Equal(ReservationStatus.Reserved, result.Status);
        Assert.Equal(5, stock.Available("A"));
        Assert.Equal(2, stock.GetCalls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Conflict_RereadCanTurnIntoOutOfStock()
    {
        var stock = new InMemoryStock(("A", 10));
        var once = true;
        stock.BeforeSave = () =>
        {
            if (!once) return;
            once = false;
            stock.ChangeBehindTheScenes("A", 1);
        };

        var result = await new StockReservationService(stock).ReserveAsync([L("A", 2)]);

        Assert.Equal(ReservationStatus.OutOfStock, result.Status);
        Assert.Equal(["A"], result.ProblemSkus);
        Assert.Equal(1, stock.Available("A"));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PermanentConflict_GivesUpAfterMaxAttempts()
    {
        var stock = new InMemoryStock(("A", 10));
        stock.BeforeSave = () => stock.ChangeBehindTheScenes("A", 10);

        var result = await new StockReservationService(stock, maxAttempts: 4).ReserveAsync([L("A", 1)]);

        Assert.Equal(ReservationStatus.Conflict, result.Status);
        Assert.Empty(result.ProblemSkus);
        Assert.Equal(4, stock.GetCalls);
        Assert.Equal(4, stock.SaveCalls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OtherErrors_PropagateWithoutRetry()
    {
        var stock = new InMemoryStock(("A", 10)) { SaveError = new TimeoutException() };
        await Assert.ThrowsAsync<TimeoutException>(() => new StockReservationService(stock).ReserveAsync([L("A", 1)]));
        Assert.Equal(1, stock.SaveCalls);

        var broken = new InMemoryStock(("A", 10)) { GetError = new InvalidOperationException() };
        await Assert.ThrowsAsync<InvalidOperationException>(() => new StockReservationService(broken).ReserveAsync([L("A", 1)]));
        Assert.Equal(1, broken.GetCalls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ManyConcurrentBuyers_NeverOversell()
    {
        var stock = new InMemoryStock(("A", 10));
        var service = new StockReservationService(stock, maxAttempts: 1000);

        var results = await Task.WhenAll(Enumerable.Range(0, 30)
            .Select(_ => Task.Run(() => service.ReserveAsync([L("A", 1)]))));

        Assert.Equal(10, results.Count(r => r.Status == ReservationStatus.Reserved));
        Assert.Equal(20, results.Count(r => r.Status == ReservationStatus.OutOfStock));
        Assert.Equal(0, stock.Available("A"));
    }
}
