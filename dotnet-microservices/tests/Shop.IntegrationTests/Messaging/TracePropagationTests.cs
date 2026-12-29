using System.Diagnostics;
using System.Text;
using Confluent.Kafka;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shop.BuildingBlocks.Messaging;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Messaging;

/// <summary>
/// Outbox публикует из фоновой задачи, где текущей активности нет. Трассу связывает только сохранённый traceparent:
/// заголовок сообщения обязан остаться в той же трассе и когда телеметрия включена.
/// </summary>
public sealed class TracePropagationTests : IDisposable
{
    private const string Stored = "00-0af7651916cd43dd8448eb211c80319c-b7ad6b7169203331-01";

    private readonly ActivityListener _listener = new()
    {
        ShouldListenTo = s => s.Name == Telemetry.SourceName,
        Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllDataAndRecorded,
    };

    public TracePropagationTests() => ActivitySource.AddActivityListener(_listener);

    public void Dispose() => _listener.Dispose();

    private static void AssertSameTrace(string header)
    {
        Assert.True(ActivityContext.TryParse(header, null, out var sent), $"не traceparent: {header}");
        Assert.True(ActivityContext.TryParse(Stored, null, out var stored));
        Assert.Equal(stored.TraceId, sent.TraceId);
        Assert.NotEqual(stored.SpanId, sent.SpanId);   // публикация - отдельный дочерний участок трассы
    }

    [Fact]
    public async Task RabbitPublisher_ContinuesStoredTrace()
    {
        var infra = new ShopInfra();
        await infra.InitializeAsync();
        try
        {
            var options = Options.Create(new InfraOptions { Prefix = infra.Prefix });
            await using var connection = new RabbitConnection(Options.Create(new RabbitOptions()), options);
            await using var publisher = new RabbitPublisher(connection);
            await using var channel = await (await connection.GetAsync()).CreateChannelAsync();
            await connection.DeclareExchangesAsync(channel);
            var queue = (await channel.QueueDeclareAsync(exclusive: true, autoDelete: true)).QueueName;
            await channel.QueueBindAsync(queue, connection.Exchange, "Probe");

            await publisher.PublishAsync("Probe", Guid.NewGuid(), "{}", Stored);

            var message = await Eventually.WaitAsync(() => channel.BasicGetAsync(queue, autoAck: true), "сообщение в очереди");
            AssertSameTrace(Encoding.UTF8.GetString((byte[])message.BasicProperties.Headers!["traceparent"]!));
        }
        finally
        {
            await infra.DisposeAsync();
        }
    }

    [Fact]
    public async Task KafkaPublisher_ContinuesStoredTrace()
    {
        var infra = new ShopInfra();
        await infra.InitializeAsync();
        try
        {
            var options = Options.Create(new InfraOptions { Prefix = infra.Prefix });
            using var publisher = new KafkaPublisher(Options.Create(new KafkaOptions()), options);

            await publisher.PublishAsync("trace", "key", Guid.NewGuid(), "Probe", "{}", Stored);

            using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
            {
                BootstrapServers = ShopInfra.KafkaBootstrap,
                GroupId = infra.Prefix + "trace-probe",
                AutoOffsetReset = AutoOffsetReset.Earliest,
            }).Build();
            consumer.Subscribe(infra.Prefix + "trace");
            var result = consumer.Consume(TimeSpan.FromSeconds(30));
            Assert.NotNull(result);
            AssertSameTrace(Encoding.UTF8.GetString(result.Message.Headers.GetLastBytes("traceparent")));
            consumer.Close();
        }
        finally
        {
            await infra.DisposeAsync();
        }
    }
}
