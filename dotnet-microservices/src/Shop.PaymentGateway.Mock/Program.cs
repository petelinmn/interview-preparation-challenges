using System.Collections.Concurrent;
using Shop.PaymentGateway.Mock;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(new ChaosHolder(builder.Configuration.GetSection("Chaos").Get<ChaosSettings>() ?? new ChaosSettings()));
builder.Services.AddSingleton<ChargeLedger>();
var app = builder.Build();

app.MapGet("/health/live", () => Results.Ok());

// Имитация боевого шлюза. Повтор запроса с тем же Idempotency-Key возвращает тот же результат, не создавая нового списания.
app.MapPost("/charge", async (ChargeRequest req, HttpRequest http, ChaosHolder chaos, ChargeLedger ledger, CancellationToken ct) =>
{
    var key = http.Headers["Idempotency-Key"].FirstOrDefault();
    if (key is not null && ledger.TryGet(key, out var previous))
        return previous!.ToResult();

    var d = ChaosPolicy.Decide(chaos.Current, req.AmountCents, Random.Shared.NextDouble(), Random.Shared.NextDouble());
    if (d.Delay > TimeSpan.Zero)
        await Task.Delay(d.Delay, ct);

    switch (d.Outcome)
    {
        case GatewayOutcome.Hang:
        case GatewayOutcome.Fail:
            return Results.StatusCode(503);
        case GatewayOutcome.Decline:
            return ledger.Record(key, new Outcome(402, null, "Недостаточно средств")).ToResult();
        default:
            return ledger.Record(key, new Outcome(200, "tx-" + Guid.NewGuid().ToString("N")[..12], null)).ToResult();
    }
});

app.MapGet("/chaos", (ChaosHolder chaos) => chaos.Current);
app.MapPut("/chaos", (ChaosSettings settings, ChaosHolder chaos) =>
{
    chaos.Current = settings;
    return Results.Ok(settings);
});
app.MapDelete("/chaos", (ChaosHolder chaos) =>
{
    chaos.Current = new ChaosSettings();
    return Results.NoContent();
});
app.MapGet("/stats", (ChargeLedger ledger) => new { Charges = ledger.Count, Approved = ledger.Approved });
app.Run();

public sealed record ChargeRequest(Guid OrderId, long AmountCents);

public sealed record Outcome(int Status, string? TransactionId, string? Reason)
{
    public IResult ToResult() => Results.Json(new { transactionId = TransactionId, reason = Reason }, statusCode: Status);
}

public sealed class ChaosHolder(ChaosSettings initial)
{
    private ChaosSettings _current = initial;
    public ChaosSettings Current
    {
        get => Volatile.Read(ref _current);
        set => Volatile.Write(ref _current, value);
    }
}

public sealed class ChargeLedger
{
    private readonly ConcurrentDictionary<string, Outcome> _byKey = new();
    private int _count;

    public int Count => _count;
    public int Approved => _byKey.Values.Count(o => o.Status == 200);

    public bool TryGet(string key, out Outcome? outcome) => _byKey.TryGetValue(key, out outcome);

    public Outcome Record(string? key, Outcome outcome)
    {
        Interlocked.Increment(ref _count);
        return key is null ? outcome : _byKey.GetOrAdd(key, outcome);
    }
}
