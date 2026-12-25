using System.Diagnostics;

namespace Shop.BuildingBlocks.Messaging;

/// <summary>Сквозная трасса через брокеры: traceparent кладём в заголовок и достаём на стороне потребителя.</summary>
public static class Telemetry
{
    public const string SourceName = "Shop.Messaging";
    public static readonly ActivitySource Source = new(SourceName);

    public static Activity? StartConsumer(string name, string? traceParent)
    {
        if (traceParent is not null && ActivityContext.TryParse(traceParent, null, out var ctx))
            return Source.StartActivity(name, ActivityKind.Consumer, ctx);
        return Source.StartActivity(name, ActivityKind.Consumer);
    }
}
