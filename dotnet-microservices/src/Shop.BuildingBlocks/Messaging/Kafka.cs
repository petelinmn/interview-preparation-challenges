using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shop.BuildingBlocks.Messaging;

public interface IKafkaPublisher
{
    Task PublishAsync(string topic, string key, Guid messageId, string type, string payloadJson, string? traceParent,
        CancellationToken ct = default);
}

public interface IKafkaHandler
{
    /// <summary>Обрабатывает одно сообщение. Бросьте исключение, чтобы попытка была повторена.</summary>
    Task HandleAsync(string topic, string key, string type, string payload, CancellationToken ct);
}

public static class KafkaAdmin
{
    public static async Task EnsureTopicsAsync(string bootstrap, IEnumerable<string> topics, int partitions = 3)
    {
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = bootstrap }).Build();
        try
        {
            await admin.CreateTopicsAsync(topics.Select(t => new TopicSpecification
            {
                Name = t, NumPartitions = partitions, ReplicationFactor = 1,
            }));
        }
        catch (CreateTopicsException e) when (e.Results.All(r =>
                                                   r.Error.Code is ErrorCode.NoError or ErrorCode.TopicAlreadyExists))
        {
            // темы уже есть: так и должно быть
        }
    }
}

public sealed class KafkaPublisher(IOptions<KafkaOptions> options, IOptions<InfraOptions> infra) : IKafkaPublisher, IDisposable
{
    private readonly Lazy<IProducer<string, string>> _producer = new(() =>
        new ProducerBuilder<string, string>(new ProducerConfig
        {
            BootstrapServers = options.Value.BootstrapServers,
            Acks = Acks.All,                 // ждём подтверждения всех реплик in-sync
            EnableIdempotence = true,        // повторы продюсера не создают дублей и не нарушают порядок
        }).Build());

    private readonly ConcurrentDictionary<string, Task> _topics = new();

    public async Task PublishAsync(string topic, string key, Guid messageId, string type, string payloadJson,
        string? traceParent, CancellationToken ct = default)
    {
        var name = infra.Value.Name(topic);
        await _topics.GetOrAdd(name, t => KafkaAdmin.EnsureTopicsAsync(options.Value.BootstrapServers, [t]));

        using var activity = Telemetry.Source.StartActivity($"kafka publish {name}", ActivityKind.Producer);
        var headers = new Headers
        {
            { "type", Encoding.UTF8.GetBytes(type) },
            { "messageId", Encoding.UTF8.GetBytes(messageId.ToString()) },
        };
        var parent = activity?.Id ?? traceParent;
        if (parent is not null)
            headers.Add("traceparent", Encoding.UTF8.GetBytes(parent));

        await _producer.Value.ProduceAsync(name,
            new Message<string, string> { Key = key, Value = payloadJson, Headers = headers }, ct);
    }

    public void Dispose()
    {
        if (_producer.IsValueCreated)
        {
            _producer.Value.Flush(TimeSpan.FromSeconds(5));
            _producer.Value.Dispose();
        }
    }
}

/// <summary>
/// Потребитель группы Kafka: смещение (offset) фиксируется только после успешной обработки, то есть
/// доставка «как минимум один раз». Неудача повторяется; после трёх попыток сообщение пропускается с ошибкой в логе
/// (в боевой системе здесь отправляют в dead-letter тему).
/// </summary>
public sealed class KafkaConsumerService(
    string groupName,
    string[] topics,
    IOptions<KafkaOptions> options,
    IOptions<InfraOptions> infra,
    IServiceScopeFactory scopes,
    ILogger<KafkaConsumerService> log) : BackgroundService
{
    public const int MaxAttempts = 3;

    protected override Task ExecuteAsync(CancellationToken ct) => Task.Run(() => LoopAsync(ct), ct);

    private async Task LoopAsync(CancellationToken ct)
    {
        var names = topics.Select(infra.Value.Name).ToArray();
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await KafkaAdmin.EnsureTopicsAsync(options.Value.BootstrapServers, names);
                using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
                {
                    BootstrapServers = options.Value.BootstrapServers,
                    GroupId = infra.Value.Name(groupName),
                    AutoOffsetReset = AutoOffsetReset.Earliest,
                    // Смещение «сохраняем» вручную ПОСЛЕ обработки, а в брокер его фоново отправляет клиент раз в секунду.
                    // Гарантия та же (как минимум один раз), но без синхронного коммита на каждое сообщение.
                    EnableAutoCommit = true,
                    AutoCommitIntervalMs = 1000,
                    EnableAutoOffsetStore = false,
                }).Build();
                consumer.Subscribe(names);
                log.LogInformation("Kafka: группа {Group} читает {Topics}", infra.Value.Name(groupName), string.Join(", ", names));

                while (!ct.IsCancellationRequested)
                {
                    var result = consumer.Consume(TimeSpan.FromMilliseconds(500));
                    if (result is null || result.IsPartitionEOF)
                        continue;

                    await ProcessAsync(result, names, ct);
                    consumer.StoreOffset(result);
                }

                consumer.Close();
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception e)
            {
                log.LogWarning(e, "Kafka-потребитель: ошибка, повтор через 2 с");
                await Task.Delay(TimeSpan.FromSeconds(2), CancellationToken.None);
            }
        }
    }

    private async Task ProcessAsync(ConsumeResult<string, string> result, string[] names, CancellationToken ct)
    {
        string Header(string name) => result.Message.Headers.TryGetLastBytes(name, out var b) ? Encoding.UTF8.GetString(b) : "";
        var type = Header("type");
        using var activity = Telemetry.StartConsumer($"kafka process {result.Topic}", Header("traceparent"));

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var handler = scope.ServiceProvider.GetRequiredKeyedService<IKafkaHandler>(groupName);
                var logicalTopic = topics[Array.IndexOf(names, result.Topic)];
                await handler.HandleAsync(logicalTopic, result.Message.Key, type, result.Message.Value, ct);
                return;
            }
            catch (Exception e) when (!ct.IsCancellationRequested)
            {
                if (attempt >= MaxAttempts)
                {
                    log.LogError(e, "Kafka: сообщение {Topic}[{Partition}]@{Offset} пропущено после {Attempts} попыток",
                        result.Topic, result.Partition.Value, result.Offset.Value, attempt);
                    return;
                }

                await Task.Delay(TimeSpan.FromMilliseconds(200 * attempt), ct);
            }
        }
    }
}
