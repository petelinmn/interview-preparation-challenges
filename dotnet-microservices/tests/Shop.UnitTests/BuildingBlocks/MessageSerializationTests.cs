using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;

namespace Shop.UnitTests.BuildingBlocks;

public class MessageSerializationTests
{
    [Fact]
    public void ReserveStock_RoundTrips_WithItems()
    {
        var original = new ReserveStock(Guid.NewGuid(), [new OrderLine(Guid.NewGuid(), 3, 1999), new OrderLine(Guid.NewGuid(), 1, 5)]);

        var copy = Json.Deserialize<ReserveStock>(Json.Serialize(original));

        Assert.Equal(original.OrderId, copy.OrderId);
        Assert.Equal(original.MessageId, copy.MessageId);
        Assert.Equal(original.OccurredAt, copy.OccurredAt);
        Assert.Equal(original.Items, copy.Items);
    }

    [Fact]
    public void Json_UsesCamelCase() =>
        Assert.Contains("\"orderId\"", Json.Serialize(new StockReserved(Guid.NewGuid())));

    [Fact]
    public void UnknownFields_AreIgnored_ForForwardCompatibility()
    {
        var id = Guid.NewGuid();
        var json = $"{{\"orderId\":\"{id}\",\"messageId\":\"{Guid.NewGuid()}\",\"newField\":123}}";
        Assert.Equal(id, Json.Deserialize<StockReserved>(json).OrderId);
    }

    [Fact]
    public void AllMessagesDeriveFromMessage_AndHaveUniqueTypeNames()
    {
        var types = typeof(Message).Assembly.GetTypes().Where(t => t.IsSubclassOf(typeof(Message))).ToList();
        Assert.NotEmpty(types);
        Assert.Equal(types.Count, types.Select(t => t.Name).Distinct().Count());   // имя типа = ключ маршрутизации
    }
}
