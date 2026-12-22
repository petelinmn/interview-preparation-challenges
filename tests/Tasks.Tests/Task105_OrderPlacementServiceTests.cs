using Tasks.InterviewTasks.Task105_OrderSaga;

namespace Tasks.Tests;

public class Task105_OrderPlacementServiceTests
{
    private const int TimeoutMs = 10_000;

    /// <summary>Все три сервиса и лог в одном фейке, с общим журналом вызовов.</summary>
    private sealed class World : IInventoryService, IPaymentService, IShippingService, ISagaLog
    {
        public List<string> Calls { get; } = [];
        public List<(string Step, Exception Error)> LoggedFailures { get; } = [];

        public Func<Task<string>> OnReserve { get; set; } = () => Task.FromResult("R1");
        public Func<Task<string>> OnCharge { get; set; } = () => Task.FromResult("P1");
        public Func<Task<string>> OnShip { get; set; } = () => Task.FromResult("S1");
        public Func<int, Task> OnRelease { get; set; } = _ => Task.CompletedTask;
        public Func<int, Task> OnRefund { get; set; } = _ => Task.CompletedTask;

        private int _releaseCalls;
        private int _refundCalls;

        public async Task<string> Reserve(long orderId) { Calls.Add("reserve"); await Task.Yield(); return await OnReserve(); }
        public async Task<string> Charge(long orderId, decimal amount) { Calls.Add($"charge:{amount.ToString(System.Globalization.CultureInfo.InvariantCulture)}"); await Task.Yield(); return await OnCharge(); }
        public async Task<string> CreateShipment(long orderId) { Calls.Add("ship"); await Task.Yield(); return await OnShip(); }
        public Task Release(string reservationId) { Calls.Add($"release:{reservationId}"); return OnRelease(++_releaseCalls); }
        public Task Refund(string paymentId) { Calls.Add($"refund:{paymentId}"); return OnRefund(++_refundCalls); }
        public void CompensationFailed(string step, Exception error) => LoggedFailures.Add((step, error));

        public OrderPlacementService Service() => new(this, this, this, this);
    }

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        var w = new World();
        Assert.Throws<ArgumentNullException>(() => new OrderPlacementService(null!, w, w, w));
        Assert.Throws<ArgumentNullException>(() => new OrderPlacementService(w, null!, w, w));
        Assert.Throws<ArgumentNullException>(() => new OrderPlacementService(w, w, null!, w));
        Assert.Throws<ArgumentNullException>(() => new OrderPlacementService(w, w, w, null!));
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task NonPositiveAmount_Throws_NoCalls(int amount)
    {
        var w = new World();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => w.Service().PlaceAsync(1, amount));
        Assert.Empty(w.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Success_RunsStepsInOrder_NoCompensation()
    {
        var w = new World();

        var placed = await w.Service().PlaceAsync(1, 99.9m);

        Assert.Equal(new PlacedOrder("R1", "P1", "S1"), placed);
        Assert.Equal(["reserve", "charge:99.9", "ship"], w.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ReserveFails_NothingToCompensate()
    {
        var error = new InvalidOperationException("no stock");
        var w = new World { OnReserve = () => Task.FromException<string>(error) };

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(() => w.Service().PlaceAsync(1, 10));

        Assert.Same(error, thrown);
        Assert.Equal(["reserve"], w.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ChargeFails_ReleasesReservation()
    {
        var error = new HttpRequestException("card declined");
        var w = new World { OnCharge = () => throw error };

        var thrown = await Assert.ThrowsAsync<HttpRequestException>(() => w.Service().PlaceAsync(1, 10));

        Assert.Same(error, thrown);
        Assert.Equal(["reserve", "charge:10", "release:R1"], w.Calls);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ShipmentFails_RefundsThenReleases()
    {
        var error = new TimeoutException();
        var w = new World { OnShip = () => Task.FromException<string>(error) };

        var thrown = await Assert.ThrowsAsync<TimeoutException>(() => w.Service().PlaceAsync(1, 10));

        Assert.Same(error, thrown);
        Assert.Equal(["reserve", "charge:10", "ship", "refund:P1", "release:R1"], w.Calls);
        Assert.Empty(w.LoggedFailures);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CompensationIsRetriedOnce()
    {
        var w = new World
        {
            OnShip = () => Task.FromException<string>(new TimeoutException()),
            OnRefund = call => call == 1 ? Task.FromException(new HttpRequestException()) : Task.CompletedTask,
        };

        await Assert.ThrowsAsync<TimeoutException>(() => w.Service().PlaceAsync(1, 10));

        Assert.Equal(["reserve", "charge:10", "ship", "refund:P1", "refund:P1", "release:R1"], w.Calls);
        Assert.Empty(w.LoggedFailures);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedCompensation_IsLogged_OthersStillRun_OriginalErrorThrown()
    {
        var original = new TimeoutException("shipping down");
        var refundError = new HttpRequestException("payments down");
        var w = new World
        {
            OnShip = () => Task.FromException<string>(original),
            OnRefund = _ => throw refundError,
        };

        var thrown = await Assert.ThrowsAsync<TimeoutException>(() => w.Service().PlaceAsync(1, 10));

        Assert.Same(original, thrown);
        Assert.Equal(["reserve", "charge:10", "ship", "refund:P1", "refund:P1", "release:R1"], w.Calls);
        Assert.Equal([(CompensationSteps.Refund, (Exception)refundError)], w.LoggedFailures);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AllCompensationsFail_BothLogged()
    {
        var w = new World
        {
            OnShip = () => Task.FromException<string>(new TimeoutException()),
            OnRefund = _ => Task.FromException(new HttpRequestException()),
            OnRelease = _ => Task.FromException(new InvalidOperationException()),
        };

        await Assert.ThrowsAsync<TimeoutException>(() => w.Service().PlaceAsync(1, 10));

        Assert.Equal([CompensationSteps.Refund, CompensationSteps.Release], w.LoggedFailures.Select(f => f.Step));
        Assert.IsType<InvalidOperationException>(w.LoggedFailures[1].Error);
    }
}
