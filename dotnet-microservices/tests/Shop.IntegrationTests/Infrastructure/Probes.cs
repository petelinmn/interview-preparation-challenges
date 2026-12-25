using System.Collections.Concurrent;
using System.Text;
using Confluent.Kafka;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;

namespace Shop.IntegrationTests.Infrastructure;

/// <summary>Подслушивает обменник RabbitMQ: собственная временная очередь, привязанная к нужным типам сообщений.</summary>
public sealed class RabbitProbe : IAsyncDisposable
{
    private readonly IConnection _connection;
    private readonly IChannel _channel;
    private readonly ConcurrentQueue<(string Type, string Json)> _received = new();
    private readonly string _exchange;

    private RabbitProbe(IConnection connection, IChannel channel, string exchange)
    {
        _connection = connection;
        _channel = channel;
        _exchange = exchange;
    }

    public static async Task<RabbitProbe> StartAsync(ShopInfra infra, params Type[] messageTypes)
    {
        var factory = new ConnectionFactory { HostName = ShopInfra.RabbitHost, Port = ShopInfra.RabbitPort, UserName = "shop", Password = "shop_pwd" };
        var connection = await factory.CreateConnectionAsync();
        var channel = await connection.CreateChannelAsync();
        var exchange = infra.Prefix + "shop";
        await channel.ExchangeDeclareAsync(exchange, ExchangeType.Topic, durable: true);
        var queue = (await channel.QueueDeclareAsync(exclusive: true, autoDelete: true)).QueueName;
        foreach (var t in messageTypes)
            await channel.QueueBindAsync(queue, exchange, t.Name);

        var probe = new RabbitProbe(connection, channel, exchange);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, ea) =>
        {
            probe._received.Enqueue((ea.BasicProperties.Type ?? ea.RoutingKey, Encoding.UTF8.GetString(ea.Body.Span)));
            return Task.CompletedTask;
        };
        await channel.BasicConsumeAsync(queue, autoAck: true, consumer);
        return probe;
    }

    /// <summary>
    /// Ждёт, пока сервис объявит очередь, привяжет её и подпишется. Сообщение, отправленное в обменник
    /// раньше привязки, пропало бы (нет очереди — некому доставить), поэтому тесты начинаются после этого момента.
    /// </summary>
    public async Task WaitForConsumerAsync(string queue, int timeoutSeconds = 40)
    {
        await Eventually.ConditionAsync(async () =>
        {
            try
            {
                await using var channel = await _connection.CreateChannelAsync();
                return (await channel.QueueDeclarePassiveAsync(queue)).ConsumerCount > 0;
            }
            catch (RabbitMQ.Client.Exceptions.OperationInterruptedException)
            {
                return false;   // очереди ещё нет
            }
        }, $"потребитель очереди {queue}", timeoutSeconds);
    }

    public IReadOnlyList<T> All<T>() where T : Message =>
        _received.Where(m => m.Type == typeof(T).Name).Select(m => Json.Deserialize<T>(m.Json)).ToList();

    public Task<T> WaitAsync<T>(Func<T, bool>? predicate = null, int timeoutSeconds = 30) where T : Message =>
        Eventually.WaitAsync(() => Task.FromResult(All<T>().FirstOrDefault(m => predicate?.Invoke(m) ?? true)),
            typeof(T).Name, timeoutSeconds);

    /// <summary>Публикует так же, как сервисы: ключ маршрутизации и заголовок Type равны имени типа.</summary>
    public async Task PublishAsync(Message message)
    {
        var props = new BasicProperties
        {
            Persistent = true, MessageId = message.MessageId.ToString(), Type = message.GetType().Name, ContentType = "application/json",
        };
        await _channel.BasicPublishAsync(_exchange, message.GetType().Name, false, props,
            Encoding.UTF8.GetBytes(Json.Serialize(message)));
    }

    /// <summary>Публикует произвольное тело под заданным типом (для «отравленных» сообщений).</summary>
    public async Task PublishRawAsync(string type, string body)
    {
        var props = new BasicProperties { Persistent = true, MessageId = Guid.NewGuid().ToString(), Type = type };
        await _channel.BasicPublishAsync(_exchange, type, false, props, Encoding.UTF8.GetBytes(body));
    }

    /// <summary>Сколько сообщений лежит в очереди (для dead-letter очередей).</summary>
    public async Task<uint> QueueDepthAsync(string queue)
    {
        try
        {
            await using var channel = await _connection.CreateChannelAsync();
            return (await channel.QueueDeclarePassiveAsync(queue)).MessageCount;
        }
        catch (RabbitMQ.Client.Exceptions.OperationInterruptedException)
        {
            return 0;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _channel.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

public sealed record KafkaRecord(string Topic, string Key, string Type, string Json)
{
    public T As<T>() => Json_Deserialize<T>(Json);

    private static T Json_Deserialize<T>(string json) => Shop.BuildingBlocks.Messaging.Json.Deserialize<T>(json);
}

/// <summary>Читает темы Kafka с самого начала отдельной группой и складывает сообщения для проверок.</summary>
public sealed class KafkaProbe : IDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private readonly ConcurrentQueue<KafkaRecord> _records = new();
    private readonly Task _loop;

    public KafkaProbe(ShopInfra infra, params string[] topics)
    {
        var names = topics.Select(t => infra.Prefix + t).ToArray();
        KafkaAdmin.EnsureTopicsAsync(ShopInfra.KafkaBootstrap, names).GetAwaiter().GetResult();
        _loop = Task.Run(() =>
        {
            using var consumer = new ConsumerBuilder<string, string>(new ConsumerConfig
            {
                BootstrapServers = ShopInfra.KafkaBootstrap,
                GroupId = infra.Prefix + "probe-" + Guid.NewGuid().ToString("N")[..6],
                AutoOffsetReset = AutoOffsetReset.Earliest,
                EnableAutoCommit = false,
            }).Build();
            consumer.Subscribe(names);
            while (!_cts.IsCancellationRequested)
            {
                try
                {
                    var r = consumer.Consume(TimeSpan.FromMilliseconds(200));
                    if (r is null)
                        continue;
                    string H(string n) => r.Message.Headers.TryGetLastBytes(n, out var b) ? Encoding.UTF8.GetString(b) : "";
                    _records.Enqueue(new KafkaRecord(r.Topic[infra.Prefix.Length..], r.Message.Key, H("type"), r.Message.Value));
                }
                catch (OperationCanceledException) { break; }
                catch (ConsumeException) { Thread.Sleep(100); }
            }

            consumer.Close();
        });
    }

    public IReadOnlyList<KafkaRecord> All(string topic) => _records.Where(r => r.Topic == topic).ToList();

    public Task<KafkaRecord> WaitAsync(string topic, Func<KafkaRecord, bool> predicate, int timeoutSeconds = 40) =>
        Eventually.WaitAsync(() => Task.FromResult(All(topic).FirstOrDefault(predicate)), $"сообщение в {topic}", timeoutSeconds);

    public void Dispose()
    {
        _cts.Cancel();
        try { _loop.Wait(TimeSpan.FromSeconds(5)); } catch { /* уборка */ }
        _cts.Dispose();
    }
}
