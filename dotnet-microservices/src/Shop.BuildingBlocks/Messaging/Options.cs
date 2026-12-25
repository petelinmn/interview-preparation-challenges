namespace Shop.BuildingBlocks.Messaging;

/// <summary>Общие настройки инфраструктуры. Prefix добавляется к именам очередей, тем и индексов: так тесты не мешают друг другу.</summary>
public sealed class InfraOptions
{
    public string Prefix { get; set; } = "";
    public int OutboxPollMs { get; set; } = 300;

    public string Name(string logical) => Prefix + logical;
}

public sealed class RabbitOptions
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 55672;
    public string User { get; set; } = "shop";
    public string Password { get; set; } = "shop_pwd";
    public string Exchange { get; set; } = "shop";
}

public sealed class KafkaOptions
{
    public string BootstrapServers { get; set; } = "127.0.0.1:59092";
}
