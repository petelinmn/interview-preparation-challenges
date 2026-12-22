using Tasks.InterviewTasks.Task96_OrderDetails;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task96_OrderDetailsServiceTests
{
    private const int TimeoutMs = 10_000;
    private static readonly TimeSpan Short = TestWait.Short;

    private sealed class FakeOrders(Func<long, Task<Order?>> handler) : IOrderRepository
    {
        public int Calls;
        public Task<Order?> GetOrder(long orderId) { Interlocked.Increment(ref Calls); return handler(orderId); }
    }

    private sealed class FakeCustomers(Func<long, Task<Customer?>> handler) : ICustomerClient
    {
        public int Calls;
        public long? LastId;
        public Task<Customer?> GetCustomer(long customerId)
        {
            Interlocked.Increment(ref Calls);
            LastId = customerId;
            return handler(customerId);
        }
    }

    private sealed class FakeDelivery(Func<long, Task<string?>> handler) : IDeliveryClient
    {
        public int Calls;
        public Task<string?> GetStatus(long orderId) { Interlocked.Increment(ref Calls); return handler(orderId); }
    }

    private static readonly Order SomeOrder = new(10, 7, 99.5m);

    private static TaskCompletionSource<T> Gate<T>() =>
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var o = new FakeOrders(_ => Task.FromResult<Order?>(null));
        var c = new FakeCustomers(_ => Task.FromResult<Customer?>(null));
        var d = new FakeDelivery(_ => Task.FromResult<string?>(null));

        Assert.Throws<ArgumentNullException>(() => new OrderDetailsService(null!, c, d));
        Assert.Throws<ArgumentNullException>(() => new OrderDetailsService(o, null!, d));
        Assert.Throws<ArgumentNullException>(() => new OrderDetailsService(o, c, null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task HappyPath_CombinesAllSources()
    {
        var orders = new FakeOrders(id => Task.FromResult<Order?>(SomeOrder with { Id = id }));
        var customers = new FakeCustomers(id => Task.FromResult<Customer?>(new Customer(id, "Ann")));
        var delivery = new FakeDelivery(_ => Task.FromResult<string?>("shipped"));

        var details = await new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10);

        Assert.Equal(new OrderDetails(10, 99.5m, "Ann", "shipped"), details);
        Assert.Equal(7, customers.LastId);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OrderNotFound_ReturnsNull_CustomerNotCalled()
    {
        var orders = new FakeOrders(_ => Task.FromResult<Order?>(null));
        var customers = new FakeCustomers(_ => Task.FromResult<Customer?>(new Customer(1, "x")));
        var delivery = new FakeDelivery(_ => Task.FromException<string?>(new InvalidOperationException()));

        var details = await new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10);

        Assert.Null(details);
        Assert.Equal(0, customers.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Delivery_StartsBeforeOrderIsLoaded()
    {
        var orderGate = Gate<Order?>();
        var orders = new FakeOrders(_ => orderGate.Task);
        var customers = new FakeCustomers(id => Task.FromResult<Customer?>(new Customer(id, "Ann")));
        var delivery = new FakeDelivery(_ => Task.FromResult<string?>("shipped"));

        var run = new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10);

        await TestWait.Until(() => Volatile.Read(ref delivery.Calls) == 1,
            "delivery should be requested without waiting for the order");
        Assert.Equal(0, customers.Calls);

        orderGate.SetResult(SomeOrder);
        var details = await run.WaitAsync(Short);
        Assert.Equal("shipped", details!.DeliveryStatus);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CustomerAndDelivery_RunAtTheSameTime()
    {
        var customerGate = Gate<Customer?>();
        var deliveryGate = Gate<string?>();
        var orders = new FakeOrders(_ => Task.FromResult<Order?>(SomeOrder));
        var customers = new FakeCustomers(_ => customerGate.Task);
        var delivery = new FakeDelivery(_ => deliveryGate.Task);

        var run = new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10);

        await TestWait.Until(() => Volatile.Read(ref customers.Calls) == 1 && Volatile.Read(ref delivery.Calls) == 1,
            "customer and delivery should be in flight together");

        deliveryGate.SetResult("shipped");
        customerGate.SetResult(new Customer(7, "Ann"));
        var details = await run.WaitAsync(Short);

        Assert.Equal(new OrderDetails(10, 99.5m, "Ann", "shipped"), details);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CustomerNotFound_UsesPlaceholder()
    {
        var orders = new FakeOrders(_ => Task.FromResult<Order?>(SomeOrder));
        var customers = new FakeCustomers(_ => Task.FromResult<Customer?>(null));
        var delivery = new FakeDelivery(_ => Task.FromResult<string?>("shipped"));

        var details = await new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10);

        Assert.Equal(OrderDetailsService.UnknownCustomer, details!.CustomerName);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("null")]
    [InlineData("async")]
    [InlineData("sync")]
    public async Task DeliveryProblems_AreNotCritical(string kind)
    {
        var orders = new FakeOrders(_ => Task.FromResult<Order?>(SomeOrder));
        var customers = new FakeCustomers(_ => Task.FromResult<Customer?>(new Customer(7, "Ann")));
        var delivery = new FakeDelivery(_ => kind switch
        {
            "null" => Task.FromResult<string?>(null),
            "async" => Task.FromException<string?>(new HttpRequestException()),
            _ => throw new HttpRequestException(),
        });

        var details = await new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10);

        Assert.Equal(new OrderDetails(10, 99.5m, "Ann", OrderDetailsService.UnknownStatus), details);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CustomerFailure_PropagatesOriginalException()
    {
        var orders = new FakeOrders(_ => Task.FromResult<Order?>(SomeOrder));
        var customers = new FakeCustomers(_ => Task.FromException<Customer?>(new TimeoutException()));
        var delivery = new FakeDelivery(_ => Task.FromResult<string?>("shipped"));

        await Assert.ThrowsAsync<TimeoutException>(() =>
            new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task OrderFailure_PropagatesOriginalException()
    {
        var orders = new FakeOrders(_ => Task.FromException<Order?>(new InvalidOperationException()));
        var customers = new FakeCustomers(_ => Task.FromResult<Customer?>(null));
        var delivery = new FakeDelivery(_ => Task.FromResult<string?>("shipped"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new OrderDetailsService(orders, customers, delivery).GetDetailsAsync(10));
        Assert.Equal(0, customers.Calls);
    }
}
