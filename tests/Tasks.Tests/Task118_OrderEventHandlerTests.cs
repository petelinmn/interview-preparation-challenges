using Tasks.InterviewTasks.Task118_EventDedup;

namespace Tasks.Tests;

public class Task118_OrderEventHandlerTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Env : IOrderViewStore, IProcessedEvents, ICustomerNotifier
    {
        public readonly Dictionary<long, OrderView> Views = new();
        public readonly HashSet<Guid> Processed = new();
        public readonly List<(long OrderId, string Status)> Notifications = new();
        public readonly List<string> Log = new();
        public Exception? UpsertError;
        public Exception? NotifyError;
        public Exception? MarkError;

        public OrderEventHandler Handler => new(this, this, this);

        public Task<OrderView?> Get(long orderId, CancellationToken cancellationToken)
        {
            Log.Add("get");
            return Task.FromResult(Views.GetValueOrDefault(orderId));
        }

        public Task Upsert(OrderView view, CancellationToken cancellationToken)
        {
            Log.Add("upsert");
            if (UpsertError is not null) return Task.FromException(UpsertError);
            Views[view.OrderId] = view;
            return Task.CompletedTask;
        }

        public Task<bool> IsProcessed(Guid eventId, CancellationToken cancellationToken)
        {
            Log.Add("check");
            return Task.FromResult(Processed.Contains(eventId));
        }

        public Task MarkProcessed(Guid eventId, CancellationToken cancellationToken)
        {
            Log.Add("mark");
            if (MarkError is not null) return Task.FromException(MarkError);
            Processed.Add(eventId);
            return Task.CompletedTask;
        }

        public Task NotifyStatusChanged(long orderId, string status, CancellationToken cancellationToken)
        {
            Log.Add("notify");
            if (NotifyError is not null) return Task.FromException(NotifyError);
            Notifications.Add((orderId, status));
            return Task.CompletedTask;
        }
    }

    private static OrderEvent Event(long version, string status, long orderId = 1) =>
        new(Guid.NewGuid(), orderId, version, status);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var env = new Env();
        Assert.Throws<ArgumentNullException>(() => new OrderEventHandler(null!, env, env));
        Assert.Throws<ArgumentNullException>(() => new OrderEventHandler(env, null!, env));
        Assert.Throws<ArgumentNullException>(() => new OrderEventHandler(env, env, null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NullEvent_Throws()
    {
        await Assert.ThrowsAsync<ArgumentNullException>(() => new Env().Handler.HandleAsync(null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FirstEvent_Applied_Notified()
    {
        var env = new Env();
        var e = Event(1, "created");

        Assert.Equal(HandleOutcome.Applied, await env.Handler.HandleAsync(e));

        Assert.Equal(new OrderView(1, 1, "created"), env.Views[1]);
        Assert.Equal([(1L, "created")], env.Notifications);
        Assert.Contains(e.EventId, env.Processed);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task StepsOrder_NotifyThenUpsertThenMark()
    {
        var env = new Env();
        await env.Handler.HandleAsync(Event(1, "created"));
        Assert.Equal(["check", "get", "notify", "upsert", "mark"], env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NewerVersion_StatusChanged_AppliedAndNotified()
    {
        var env = new Env();
        env.Views[1] = new OrderView(1, 1, "created");

        Assert.Equal(HandleOutcome.Applied, await env.Handler.HandleAsync(Event(2, "paid")));

        Assert.Equal(new OrderView(1, 2, "paid"), env.Views[1]);
        Assert.Equal([(1L, "paid")], env.Notifications);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NewerVersion_SameStatus_AppliedWithoutNotification()
    {
        var env = new Env();
        env.Views[1] = new OrderView(1, 1, "paid");

        Assert.Equal(HandleOutcome.Applied, await env.Handler.HandleAsync(Event(2, "paid")));

        Assert.Equal(2, env.Views[1].Version);
        Assert.Empty(env.Notifications);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SameEventTwice_Duplicate_NoSideEffects()
    {
        var env = new Env();
        var e = Event(1, "created");
        await env.Handler.HandleAsync(e);
        env.Log.Clear();

        Assert.Equal(HandleOutcome.Duplicate, await env.Handler.HandleAsync(e));

        Assert.Equal(["check"], env.Log);
        Assert.Single(env.Notifications);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(2)]
    [InlineData(3)]
    public async Task OlderOrEqualVersion_Stale_MarkedProcessed(long version)
    {
        var env = new Env();
        env.Views[1] = new OrderView(1, 3, "shipped");
        var e = Event(version, "paid");

        Assert.Equal(HandleOutcome.Stale, await env.Handler.HandleAsync(e));

        Assert.Equal(new OrderView(1, 3, "shipped"), env.Views[1]);
        Assert.Empty(env.Notifications);
        Assert.Contains(e.EventId, env.Processed);
        Assert.DoesNotContain("upsert", env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OutOfOrder_FinalStateIsNewest()
    {
        var env = new Env();
        await env.Handler.HandleAsync(Event(1, "created"));
        await env.Handler.HandleAsync(Event(3, "shipped"));
        Assert.Equal(HandleOutcome.Stale, await env.Handler.HandleAsync(Event(2, "paid")));

        Assert.Equal(new OrderView(1, 3, "shipped"), env.Views[1]);
        Assert.Equal([(1L, "created"), (1L, "shipped")], env.Notifications);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentOrders_Independent()
    {
        var env = new Env();
        await env.Handler.HandleAsync(Event(5, "paid", orderId: 1));
        Assert.Equal(HandleOutcome.Applied, await env.Handler.HandleAsync(Event(1, "created", orderId: 2)));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NotifyFails_NothingWritten_RetryNotifies()
    {
        var env = new Env();
        var e = Event(1, "created");
        env.NotifyError = new TimeoutException("push");

        await Assert.ThrowsAsync<TimeoutException>(() => env.Handler.HandleAsync(e));
        Assert.Empty(env.Views);
        Assert.Empty(env.Processed);

        env.NotifyError = null;
        Assert.Equal(HandleOutcome.Applied, await env.Handler.HandleAsync(e));
        Assert.Equal([(1L, "created")], env.Notifications);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UpsertFails_RetryNotifiesAgain_NotificationNotLost()
    {
        var env = new Env();
        env.Views[1] = new OrderView(1, 1, "created");
        var e = Event(2, "paid");
        env.UpsertError = new TimeoutException("db");

        await Assert.ThrowsAsync<TimeoutException>(() => env.Handler.HandleAsync(e));
        Assert.Empty(env.Processed);

        env.UpsertError = null;
        Assert.Equal(HandleOutcome.Applied, await env.Handler.HandleAsync(e));

        Assert.Equal([(1L, "paid"), (1L, "paid")], env.Notifications);
        Assert.Equal(new OrderView(1, 2, "paid"), env.Views[1]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MarkFails_Retry_IsStale_NoSecondNotification()
    {
        var env = new Env();
        var e = Event(1, "created");
        env.MarkError = new TimeoutException("db");

        await Assert.ThrowsAsync<TimeoutException>(() => env.Handler.HandleAsync(e));
        Assert.Single(env.Notifications);

        env.MarkError = null;
        Assert.Equal(HandleOutcome.Stale, await env.Handler.HandleAsync(e));
        Assert.Single(env.Notifications);
        Assert.Contains(e.EventId, env.Processed);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EveryStatusChange_NotifiedAtLeastOnce_UnderRandomFailures()
    {
        var env = new Env();
        var random = new Random(42);
        string[] statuses = ["created", "paid", "packed", "shipped", "delivered"];
        var events = statuses.Select((s, i) => Event(i + 1, s)).ToArray();

        foreach (var e in events)
        {
            while (true)
            {
                env.NotifyError = random.Next(4) == 0 ? new TimeoutException() : null;
                env.UpsertError = random.Next(4) == 0 ? new TimeoutException() : null;
                env.MarkError = random.Next(4) == 0 ? new TimeoutException() : null;
                try
                {
                    await env.Handler.HandleAsync(e);
                    break;
                }
                catch (TimeoutException)
                {
                    // Брокер повторит.
                }
            }
        }

        foreach (var s in statuses)
            Assert.Contains((1L, s), env.Notifications);
        Assert.Equal(new OrderView(1, 5, "delivered"), env.Views[1]);
    }
}
