using Tasks.InterviewTasks.Task125_OrderCancellation;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task125_OrderCancellationServiceTests
{
    private const int TimeoutMs = 10_000;

    private sealed class Env : IOrderStore, IPayments, ICustomerMailer
    {
        public readonly Dictionary<long, Order> Orders = new();
        public readonly List<string> Log = new();
        public readonly ManualTimeProvider Time = new();
        public Exception? RefundError;
        public Exception? MailError;

        public OrderCancellationService Service => new(this, this, this, Time);

        public void Add(OrderStatus status, TimeSpan? paidAgo = null, long id = 1, long customer = 7) =>
            Orders[id] = new Order(id, customer, status, 120.5m, paidAgo is null ? null : Time.GetUtcNow() - paidAgo.Value);

        public Task<Order?> Get(long orderId, CancellationToken cancellationToken) =>
            Task.FromResult(Orders.GetValueOrDefault(orderId));

        public Task SetStatus(long orderId, OrderStatus status, CancellationToken cancellationToken)
        {
            Log.Add($"status {orderId} {status}");
            Orders[orderId] = Orders[orderId] with { Status = status };
            return Task.CompletedTask;
        }

        public Task Refund(long orderId, decimal amount, CancellationToken cancellationToken)
        {
            Log.Add($"refund {orderId} {amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}");
            return RefundError is null ? Task.CompletedTask : Task.FromException(RefundError);
        }

        public Task SendCancelled(long customerId, long orderId, CancellationToken cancellationToken)
        {
            Log.Add($"mail {customerId} {orderId}");
            return MailError is null ? Task.CompletedTask : Task.FromException(MailError);
        }
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var env = new Env();
        Assert.Throws<ArgumentNullException>(() => new OrderCancellationService(null!, env, env, env.Time));
        Assert.Throws<ArgumentNullException>(() => new OrderCancellationService(env, null!, env, env.Time));
        Assert.Throws<ArgumentNullException>(() => new OrderCancellationService(env, env, null!, env.Time));
        Assert.Throws<ArgumentNullException>(() => new OrderCancellationService(env, env, env, null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task UnknownOrder_NotFound()
    {
        var env = new Env();
        Assert.Equal(CancelResult.NotFound, await env.Service.CancelAsync(1, 7));
        Assert.Empty(env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SomeoneElsesOrder_NotFound()
    {
        var env = new Env();
        env.Add(OrderStatus.Created, customer: 7);

        Assert.Equal(CancelResult.NotFound, await env.Service.CancelAsync(1, customerId: 8));
        Assert.Empty(env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Created_CancelledWithoutRefund_ThenMail()
    {
        var env = new Env();
        env.Add(OrderStatus.Created);

        Assert.Equal(CancelResult.Cancelled, await env.Service.CancelAsync(1, 7));
        Assert.Equal(["status 1 Cancelled", "mail 7 1"], env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PaidWithinWindow_RefundThenStatusThenMail()
    {
        var env = new Env();
        env.Add(OrderStatus.Paid, paidAgo: TimeSpan.FromMinutes(30));

        Assert.Equal(CancelResult.Cancelled, await env.Service.CancelAsync(1, 7));
        Assert.Equal(["refund 1 120.5", "status 1 Cancelled", "mail 7 1"], env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PaidJustBeforeWindowEnds_Allowed()
    {
        var env = new Env();
        env.Add(OrderStatus.Paid, paidAgo: OrderCancellationService.CancellationWindow - TimeSpan.FromTicks(1));
        Assert.Equal(CancelResult.Cancelled, await env.Service.CancelAsync(1, 7));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task PaidExactlyAtWindowEnd_TooLate()
    {
        var env = new Env();
        env.Add(OrderStatus.Paid, paidAgo: OrderCancellationService.CancellationWindow);

        Assert.Equal(CancelResult.TooLate, await env.Service.CancelAsync(1, 7));
        Assert.Empty(env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task WindowUsesTimeProvider()
    {
        var env = new Env();
        env.Add(OrderStatus.Paid, paidAgo: TimeSpan.Zero);
        env.Time.Advance(TimeSpan.FromHours(3));

        Assert.Equal(CancelResult.TooLate, await env.Service.CancelAsync(1, 7));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(OrderStatus.Shipped)]
    [InlineData(OrderStatus.Delivered)]
    public async Task ShippedOrDelivered_TooLate(OrderStatus status)
    {
        var env = new Env();
        env.Add(status, paidAgo: TimeSpan.FromMinutes(1));

        Assert.Equal(CancelResult.TooLate, await env.Service.CancelAsync(1, 7));
        Assert.Empty(env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AlreadyCancelled_NothingDone()
    {
        var env = new Env();
        env.Add(OrderStatus.Cancelled, paidAgo: TimeSpan.FromMinutes(1));

        Assert.Equal(CancelResult.AlreadyCancelled, await env.Service.CancelAsync(1, 7));
        Assert.Empty(env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RefundFails_StatusUnchanged_Throws()
    {
        var env = new Env();
        env.Add(OrderStatus.Paid, paidAgo: TimeSpan.FromMinutes(1));
        env.RefundError = new TimeoutException("bank");

        await Assert.ThrowsAsync<TimeoutException>(() => env.Service.CancelAsync(1, 7));

        Assert.Equal(OrderStatus.Paid, env.Orders[1].Status);
        Assert.Equal(["refund 1 120.5"], env.Log);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MailFails_StillCancelled()
    {
        var env = new Env();
        env.Add(OrderStatus.Created);
        env.MailError = new IOException("smtp");

        Assert.Equal(CancelResult.Cancelled, await env.Service.CancelAsync(1, 7));
        Assert.Equal(OrderStatus.Cancelled, env.Orders[1].Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SecondCancel_AlreadyCancelled()
    {
        var env = new Env();
        env.Add(OrderStatus.Paid, paidAgo: TimeSpan.FromMinutes(1));

        await env.Service.CancelAsync(1, 7);
        Assert.Equal(CancelResult.AlreadyCancelled, await env.Service.CancelAsync(1, 7));
        Assert.Single(env.Log, l => l.StartsWith("refund"));
    }
}
