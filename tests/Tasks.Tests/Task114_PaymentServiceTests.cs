using System.Collections.Concurrent;
using Tasks.InterviewTasks.Task114_IdempotentPayments;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task114_PaymentServiceTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeGateway : IPaymentGateway
    {
        public readonly ConcurrentQueue<(string Key, string Account, decimal Amount)> Charges = new();
        public Func<string, CancellationToken, Task>? Handler;
        private int _n;

        public async Task<string> Charge(string idempotencyKey, string accountId, decimal amount, CancellationToken cancellationToken)
        {
            Charges.Enqueue((idempotencyKey, accountId, amount));
            if (Handler is not null) await Handler(idempotencyKey, cancellationToken);
            return "pay" + Interlocked.Increment(ref _n);
        }
    }

    private sealed class FakeStore : IIdempotencyStore
    {
        public readonly ConcurrentDictionary<string, StoredPayment> Data = new();

        public async Task<StoredPayment?> Get(string idempotencyKey, CancellationToken cancellationToken)
        {
            await Task.Yield();
            return Data.GetValueOrDefault(idempotencyKey);
        }

        public async Task Save(string idempotencyKey, StoredPayment payment, CancellationToken cancellationToken)
        {
            await Task.Yield();
            Data[idempotencyKey] = payment;
        }
    }

    private static (PaymentService Service, FakeGateway Gateway, FakeStore Store) Create()
    {
        var gateway = new FakeGateway();
        var store = new FakeStore();
        return (new PaymentService(gateway, store), gateway, store);
    }

    private static TaskCompletionSource Gate() => new(TaskCreationOptions.RunContinuationsAsynchronously);

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new PaymentService(null!, new FakeStore()));
        Assert.Throws<ArgumentNullException>(() => new PaymentService(new FakeGateway(), null!));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidatesRequest()
    {
        var (service, gateway, _) = Create();

        await Assert.ThrowsAsync<ArgumentException>(() => service.PayAsync(new PaymentRequest("", "acc", 10)));
        await Assert.ThrowsAsync<ArgumentException>(() => service.PayAsync(new PaymentRequest("k", " ", 10)));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.PayAsync(new PaymentRequest("k", "acc", 0)));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.PayAsync(new PaymentRequest("k", "acc", -1)));
        Assert.Empty(gateway.Charges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NewKey_Charges_PassesKeyToGateway_AndSaves()
    {
        var (service, gateway, store) = Create();

        var result = await service.PayAsync(new PaymentRequest("k1", "acc", 10.5m));

        Assert.Equal(new PaymentResult(PaymentStatus.Charged, "pay1"), result);
        Assert.Equal([("k1", "acc", 10.5m)], gateway.Charges);
        Assert.Equal(new StoredPayment("acc", 10.5m, "pay1"), store.Data["k1"]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SameKeySamePayload_Replayed_NoSecondCharge()
    {
        var (service, gateway, _) = Create();
        await service.PayAsync(new PaymentRequest("k1", "acc", 10));

        var result = await service.PayAsync(new PaymentRequest("k1", "acc", 10));

        Assert.Equal(new PaymentResult(PaymentStatus.Replayed, "pay1"), result);
        Assert.Single(gateway.Charges);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("other", 10)]
    [InlineData("acc", 11)]
    public async Task SameKeyDifferentPayload_KeyReused(string account, int amount)
    {
        var (service, gateway, _) = Create();
        await service.PayAsync(new PaymentRequest("k1", "acc", 10));

        var result = await service.PayAsync(new PaymentRequest("k1", account, amount));

        Assert.Equal(new PaymentResult(PaymentStatus.KeyReused, null), result);
        Assert.Single(gateway.Charges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ExistingKeyInStore_FromAnotherInstance_IsReplayed()
    {
        var (service, gateway, store) = Create();
        store.Data["k1"] = new StoredPayment("acc", 5, "earlier");

        var result = await service.PayAsync(new PaymentRequest("k1", "acc", 5));

        Assert.Equal(new PaymentResult(PaymentStatus.Replayed, "earlier"), result);
        Assert.Empty(gateway.Charges);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentSameKey_ChargesOnce()
    {
        var (service, gateway, _) = Create();
        var gate = Gate();
        gateway.Handler = (_, _) => gate.Task;

        var tasks = Enumerable.Range(0, 10)
            .Select(_ => Task.Run(() => service.PayAsync(new PaymentRequest("k1", "acc", 10))))
            .ToArray();

        await TestWait.Until(() => gateway.Charges.Count == 1);
        await Task.Delay(50);
        Assert.Single(gateway.Charges);
        gate.SetResult();

        var results = await Task.WhenAll(tasks);
        Assert.Single(gateway.Charges);
        Assert.Equal(1, results.Count(r => r.Status == PaymentStatus.Charged));
        Assert.Equal(9, results.Count(r => r == new PaymentResult(PaymentStatus.Replayed, "pay1")));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ConcurrentSameKey_DifferentPayload_WaitsThenKeyReused()
    {
        var (service, gateway, _) = Create();
        var gate = Gate();
        gateway.Handler = (_, _) => gate.Task;

        var first = service.PayAsync(new PaymentRequest("k1", "acc", 10));
        await TestWait.Until(() => gateway.Charges.Count == 1);

        var second = service.PayAsync(new PaymentRequest("k1", "acc", 99));
        await Task.Delay(50);
        Assert.False(second.IsCompleted);

        gate.SetResult();
        Assert.Equal(PaymentStatus.Charged, (await first).Status);
        Assert.Equal(new PaymentResult(PaymentStatus.KeyReused, null), await second);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DifferentKeys_DoNotWaitForEachOther()
    {
        var (service, gateway, _) = Create();
        var gate = Gate();
        gateway.Handler = (key, _) => key == "slow" ? gate.Task : Task.CompletedTask;

        var slow = service.PayAsync(new PaymentRequest("slow", "acc", 10));
        await TestWait.Until(() => gateway.Charges.Count == 1);

        var fast = await service.PayAsync(new PaymentRequest("fast", "acc", 10)).WaitAsync(TestWait.Short);
        Assert.Equal(PaymentStatus.Charged, fast.Status);

        gate.SetResult();
        await slow;
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task GatewayFailure_Propagates_NothingSaved_NextAttemptCharges()
    {
        var (service, gateway, store) = Create();
        gateway.Handler = (_, _) => Task.FromException(new TimeoutException("bank"));

        await Assert.ThrowsAsync<TimeoutException>(() => service.PayAsync(new PaymentRequest("k1", "acc", 10)));
        Assert.Empty(store.Data);

        gateway.Handler = null;
        var result = await service.PayAsync(new PaymentRequest("k1", "acc", 10));
        Assert.Equal(PaymentStatus.Charged, result.Status);
        Assert.Equal(2, gateway.Charges.Count);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task GatewayFailure_WaiterTriesItself()
    {
        var (service, gateway, _) = Create();
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        gateway.Handler = (_, _) => Interlocked.Increment(ref calls) == 1 ? gate.Task : Task.CompletedTask;

        var first = service.PayAsync(new PaymentRequest("k1", "acc", 10));
        await TestWait.Until(() => gateway.Charges.Count == 1);
        var second = service.PayAsync(new PaymentRequest("k1", "acc", 10));

        gate.SetException(new TimeoutException("bank"));

        await Assert.ThrowsAsync<TimeoutException>(() => first);
        Assert.Equal(PaymentStatus.Charged, (await second).Status);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelWhileWaiting_Throws_FirstStillCompletes()
    {
        var (service, gateway, _) = Create();
        var gate = Gate();
        gateway.Handler = (_, _) => gate.Task;
        using var cts = new CancellationTokenSource();

        var first = service.PayAsync(new PaymentRequest("k1", "acc", 10));
        await TestWait.Until(() => gateway.Charges.Count == 1);
        var waiter = service.PayAsync(new PaymentRequest("k1", "acc", 10), cts.Token);

        cts.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiter);

        gate.SetResult();
        Assert.Equal(PaymentStatus.Charged, (await first).Status);
        Assert.Equal(0, service.InFlightKeys);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoStateLeft_AfterManyPayments()
    {
        var (service, gateway, _) = Create();
        gateway.Handler = async (_, _) => await Task.Yield();

        await Task.WhenAll(Enumerable.Range(0, 200).Select(i => Task.Run(() =>
            service.PayAsync(new PaymentRequest("k" + (i % 20), "acc", 10)))));

        Assert.Equal(20, gateway.Charges.Count);
        Assert.Equal(0, service.InFlightKeys);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoStateLeft_AfterFailure()
    {
        var (service, gateway, _) = Create();
        gateway.Handler = (_, _) => Task.FromException(new TimeoutException());

        await Assert.ThrowsAsync<TimeoutException>(() => service.PayAsync(new PaymentRequest("k1", "acc", 10)));
        Assert.Equal(0, service.InFlightKeys);
    }
}
