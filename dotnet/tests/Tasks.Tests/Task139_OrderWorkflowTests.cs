using Tasks.InterviewTasks.Task139_OrderWorkflow;

namespace Tasks.Tests;

public class Task139_OrderWorkflowTests
{
    private sealed class FakeRepository : IOrderRepository
    {
        public readonly Dictionary<long, OrderRecord> Orders = new();
        public int GetCalls;
        public int UpdateCalls;
        public CancellationToken LastToken;

        /// <summary>Вызывается перед каждым TryUpdateAsync: имитирует параллельное изменение.</summary>
        public Action<int>? BeforeUpdate;

        public Task<OrderRecord?> GetAsync(long orderId, CancellationToken ct)
        {
            GetCalls++;
            LastToken = ct;
            return Task.FromResult(Orders.GetValueOrDefault(orderId));
        }

        public Task<bool> TryUpdateAsync(long orderId, OrderStatus newStatus, int expectedVersion, CancellationToken ct)
        {
            UpdateCalls++;
            BeforeUpdate?.Invoke(UpdateCalls);
            if (!Orders.TryGetValue(orderId, out var order) || order.Version != expectedVersion)
                return Task.FromResult(false);
            Orders[orderId] = order with { Status = newStatus, Version = order.Version + 1 };
            return Task.FromResult(true);
        }
    }

    private readonly FakeRepository _repo = new();

    private OrderWorkflow Create(int attempts = 3) => new(_repo, attempts);

    private void Seed(OrderStatus status, int version = 1) => _repo.Orders[1] = new OrderRecord(1, status, version);

    [Fact]
    public void Constructor_ValidatesAttempts() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new OrderWorkflow(_repo, 0));

    [Fact(Timeout = 10_000)]
    public async Task NotFound()
    {
        var result = await Create().TransitionAsync(99, OrderStatus.Paid);

        Assert.Equal(TransitionOutcome.NotFound, result.Outcome);
        Assert.Equal(0, _repo.UpdateCalls);
    }

    [Theory]
    [InlineData(OrderStatus.New, OrderStatus.Paid)]
    [InlineData(OrderStatus.New, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Paid, OrderStatus.Packed)]
    [InlineData(OrderStatus.Paid, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Packed, OrderStatus.Shipped)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Delivered)]
    public async Task AllowedTransitions_Apply(OrderStatus from, OrderStatus to)
    {
        Seed(from, version: 5);

        var result = await Create().TransitionAsync(1, to);

        Assert.Equal(TransitionOutcome.Applied, result.Outcome);
        Assert.Equal(to, result.Current);
        Assert.Equal(new OrderRecord(1, to, 6), _repo.Orders[1]);
    }

    [Theory]
    [InlineData(OrderStatus.New, OrderStatus.Shipped)]
    [InlineData(OrderStatus.New, OrderStatus.Delivered)]
    [InlineData(OrderStatus.Paid, OrderStatus.New)]
    [InlineData(OrderStatus.Packed, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Shipped, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Delivered, OrderStatus.Cancelled)]
    [InlineData(OrderStatus.Cancelled, OrderStatus.Paid)]
    public async Task ForbiddenTransitions_AreRejected(OrderStatus from, OrderStatus to)
    {
        Seed(from);

        var result = await Create().TransitionAsync(1, to);

        Assert.Equal(TransitionOutcome.InvalidTransition, result.Outcome);
        Assert.Equal(from, result.Current);
        Assert.Equal(0, _repo.UpdateCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task SameStatus_IsAlreadyInState_WithoutUpdate()
    {
        Seed(OrderStatus.Paid);

        var result = await Create().TransitionAsync(1, OrderStatus.Paid);

        Assert.Equal(TransitionOutcome.AlreadyInState, result.Outcome);
        Assert.Equal(0, _repo.UpdateCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task Conflict_RereadsAndRetries()
    {
        Seed(OrderStatus.New, 1);
        // Первая запись проигрывает: кто-то только что изменил заказ, не меняя статус (версия выросла).
        _repo.BeforeUpdate = call =>
        {
            if (call == 1) _repo.Orders[1] = _repo.Orders[1] with { Version = 2 };
        };

        var result = await Create().TransitionAsync(1, OrderStatus.Paid);

        Assert.Equal(TransitionOutcome.Applied, result.Outcome);
        Assert.Equal(2, _repo.UpdateCalls);
        Assert.Equal(2, _repo.GetCalls);
        Assert.Equal(new OrderRecord(1, OrderStatus.Paid, 3), _repo.Orders[1]);
    }

    [Fact(Timeout = 10_000)]
    public async Task Conflict_ConcurrentSameTransition_BecomesAlreadyInState()
    {
        Seed(OrderStatus.New, 1);
        _repo.BeforeUpdate = call =>
        {
            if (call == 1) _repo.Orders[1] = new OrderRecord(1, OrderStatus.Paid, 2);
        };

        var result = await Create().TransitionAsync(1, OrderStatus.Paid);

        Assert.Equal(TransitionOutcome.AlreadyInState, result.Outcome);
        Assert.Equal(1, _repo.UpdateCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task Conflict_ConcurrentCancel_MakesTransitionInvalid()
    {
        Seed(OrderStatus.Paid, 1);
        _repo.BeforeUpdate = call =>
        {
            if (call == 1) _repo.Orders[1] = new OrderRecord(1, OrderStatus.Cancelled, 2);
        };

        var result = await Create().TransitionAsync(1, OrderStatus.Packed);

        Assert.Equal(TransitionOutcome.InvalidTransition, result.Outcome);
        Assert.Equal(OrderStatus.Cancelled, result.Current);
        Assert.Equal(OrderStatus.Cancelled, _repo.Orders[1].Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task Conflict_OrderDeletedMeanwhile_IsNotFound()
    {
        Seed(OrderStatus.New, 1);
        _repo.BeforeUpdate = _ => _repo.Orders.Remove(1);

        var result = await Create().TransitionAsync(1, OrderStatus.Paid);

        Assert.Equal(TransitionOutcome.NotFound, result.Outcome);
    }

    [Fact(Timeout = 10_000)]
    public async Task PersistentConflict_GivesUpAfterMaxAttempts()
    {
        Seed(OrderStatus.New, 1);
        _repo.BeforeUpdate = _ => _repo.Orders[1] = _repo.Orders[1] with { Version = _repo.Orders[1].Version + 1 };

        var result = await Create(attempts: 4).TransitionAsync(1, OrderStatus.Paid);

        Assert.Equal(TransitionOutcome.Conflict, result.Outcome);
        Assert.Equal(4, _repo.UpdateCalls);
        Assert.Equal(OrderStatus.New, _repo.Orders[1].Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task TokenIsPassedToRepository()
    {
        Seed(OrderStatus.New);
        using var cts = new CancellationTokenSource();

        await Create().TransitionAsync(1, OrderStatus.Paid, cts.Token);

        Assert.Equal(cts.Token, _repo.LastToken);
    }

    [Fact(Timeout = 20_000)]
    public async Task ParallelTransitions_OnlyOneWins()
    {
        // Реальная гонка: один и тот же переход из 16 потоков. Хранилище с блокировкой.
        var repo = new LockedRepository();
        var workflow = new OrderWorkflow(repo, maxAttempts: 20);

        var results = await Task.WhenAll(Enumerable.Range(0, 16)
            .Select(_ => Task.Run(() => workflow.TransitionAsync(1, OrderStatus.Paid))));

        Assert.Equal(1, results.Count(r => r.Outcome == TransitionOutcome.Applied));
        Assert.Equal(15, results.Count(r => r.Outcome == TransitionOutcome.AlreadyInState));
        Assert.Equal(2, repo.Version);
    }

    private sealed class LockedRepository : IOrderRepository
    {
        private readonly object _sync = new();
        private OrderStatus _status = OrderStatus.New;
        private int _version = 1;

        public int Version { get { lock (_sync) return _version; } }

        public async Task<OrderRecord?> GetAsync(long orderId, CancellationToken ct)
        {
            await Task.Yield();
            lock (_sync) return new OrderRecord(orderId, _status, _version);
        }

        public async Task<bool> TryUpdateAsync(long orderId, OrderStatus newStatus, int expectedVersion, CancellationToken ct)
        {
            await Task.Yield();
            lock (_sync)
            {
                if (_version != expectedVersion) return false;
                _status = newStatus;
                _version++;
                return true;
            }
        }
    }
}
