using System.Diagnostics;

namespace Shop.BuildingBlocks.Messaging;

/// <summary>Сквозная трасса через брокеры: traceparent кладём в заголовок и достаём на стороне потребителя.</summary>
public static class Telemetry
{
    public const string SourceName = "Shop.Messaging";
    public static readonly ActivitySource Source = new(SourceName);

    /// <summary>
    /// Публикация из outbox идёт в фоновой задаче без текущей активности, поэтому родителя берём из сохранённого traceparent.
    /// </summary>
    public static Activity? StartProducer(string name, string? traceParent) => Start(name, ActivityKind.Producer, traceParent);

    public static Activity? StartConsumer(string name, string? traceParent)
        => Start(name, ActivityKind.Consumer, traceParent);

    private static Activity? Start(string name, ActivityKind kind, string? traceParent) =>
        traceParent is not null && ActivityContext.TryParse(traceParent, null, out var ctx)
            ? Source.StartActivity(name, kind, ctx)
            : Source.StartActivity(name, kind);
}
