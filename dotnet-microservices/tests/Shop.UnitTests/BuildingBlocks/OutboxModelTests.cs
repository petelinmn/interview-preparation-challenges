using System.Diagnostics;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;

namespace Shop.UnitTests.BuildingBlocks;

public class OutboxModelTests
{
    [Fact]
    public void Create_CapturesTypeIdAndPayload()
    {
        var msg = new StockReserved(Guid.NewGuid());
        var row = OutboxModel.Create(Destinations.Rabbit, "", null, msg);

        Assert.Equal("StockReserved", row.Type);
        Assert.Equal(msg.MessageId, row.MessageId);
        Assert.Null(row.SentAt);
        Assert.Equal(msg.OrderId, Json.Deserialize<StockReserved>(row.Payload).OrderId);
    }

    [Fact]
    public void Create_KeepsKafkaTopicAndKey()
    {
        var row = OutboxModel.Create(Destinations.Kafka, Topics.ProductEvents, "k1",
            new ProductChanged(Guid.NewGuid(), "s", "n", "d", 100, 5, 3));

        Assert.Equal(Destinations.Kafka, row.Destination);
        Assert.Equal("product-events", row.Target);
        Assert.Equal("k1", row.Key);
    }

    [Fact]
    public void Create_CapturesCurrentTraceParent()
    {
        using var listener = new ActivityListener
        {
            ShouldListenTo = _ => true, Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData,
        };
        ActivitySource.AddActivityListener(listener);
        using var source = new ActivitySource("test");
        using var activity = source.StartActivity("op");

        var row = OutboxModel.Create(Destinations.Rabbit, "", null, new StockReserved(Guid.NewGuid()));

        Assert.Equal(activity!.Id, row.TraceParent);
    }

    [Fact]
    public void EachMessage_GetsUniqueId() =>
        Assert.NotEqual(new StockReserved(Guid.Empty).MessageId, new StockReserved(Guid.Empty).MessageId);
}
