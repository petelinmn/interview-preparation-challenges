using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shop.Contracts.Messages;

namespace Shop.BuildingBlocks.Messaging;

public interface IRabbitPublisher
{
    /// <summary>Публикует в topic-обменник; ключ маршрутизации = имя типа сообщения.</summary>
    Task PublishAsync(string type, Guid messageId, string payloadJson, string? traceParent, CancellationToken ct = default);
}

public interface IMessageHandler<in T> where T : Message
{
    Task HandleAsync(T message, CancellationToken ct);
}

/// <summary>Одно соединение на процесс, один канал с подтверждениями публикации (publisher confirms).</summary>
public sealed class RabbitConnection(IOptions<RabbitOptions> options, IOptions<InfraOptions> infra) : IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public RabbitOptions Options => options.Value;
    public string Exchange => infra.Value.Name(options.Value.Exchange);
    public string DeadLetterExchange => Exchange + ".dead-letter";

    public async Task<IConnection> GetAsync(CancellationToken ct = default)
    {
        if (_connection is { IsOpen: true })
            return _connection;
        await _gate.WaitAsync(ct);
        try
        {
            if (_connection is { IsOpen: true })
                return _connection;
            var o = options.Value;
            var factory = new ConnectionFactory
            {
                HostName = o.Host, Port = o.Port, UserName = o.User, Password = o.Password,
                AutomaticRecoveryEnabled = true,
            };
            _connection = await factory.CreateConnectionAsync(ct);
            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DeclareExchangesAsync(IChannel channel, CancellationToken ct = default)
    {
        await channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: ct);
        await channel.ExchangeDeclareAsync(DeadLetterExchange, ExchangeType.Direct, durable: true, cancellationToken: ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is not null)
            await _connection.DisposeAsync();
    }
}

public sealed class RabbitPublisher(RabbitConnection connection) : IRabbitPublisher, IAsyncDisposable
{
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IChannel? _channel;

    private async Task<IChannel> ChannelAsync(CancellationToken ct)
    {
        if (_channel is { IsOpen: true })
            return _channel;
        var conn = await connection.GetAsync(ct);
        _channel = await conn.CreateChannelAsync(
            new CreateChannelOptions(publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true),
            ct);
        await connection.DeclareExchangesAsync(_channel, ct);
        return _channel;
    }

    public async Task PublishAsync(string type, Guid messageId, string payloadJson, string? traceParent, CancellationToken ct = default)
    {
        using var activity = Telemetry.StartProducer($"rabbitmq publish {type}", traceParent);
        var props = new BasicProperties
        {
            Persistent = true,
            MessageId = messageId.ToString(),
            Type = type,
            ContentType = "application/json",
            Headers = new Dictionary<string, object?> { ["traceparent"] = activity?.Id ?? traceParent },
        };

        // Замок нужен только для создания канала. Публикации идут параллельно: каждая ждёт СВОЁ подтверждение (confirm),
        // и сотни сообщений в секунду не упираются в один сетевой круг на каждое (кворумная очередь подтверждает после fsync).
        IChannel channel;
        await _gate.WaitAsync(ct);
        try
        {
            channel = await ChannelAsync(ct);
        }
        finally
        {
            _gate.Release();
        }

        // С включёнными confirms метод возвращается, когда брокер подтвердил приём; иначе бросает исключение.
        await channel.BasicPublishAsync(connection.Exchange, type, mandatory: false, props,
            System.Text.Encoding.UTF8.GetBytes(payloadJson), ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
            await _channel.DisposeAsync();
    }
}

/// <summary>Описание потребителя: очередь сервиса и таблица «тип сообщения -> обработчик».</summary>
public sealed class RabbitConsumerBuilder
{
    internal readonly Dictionary<string, Func<IServiceProvider, ReadOnlyMemory<byte>, CancellationToken, Task>> Routes = new();

    public RabbitConsumerBuilder On<T, THandler>() where T : Message where THandler : class, IMessageHandler<T>
    {
        Routes[typeof(T).Name] = (sp, body, ct) =>
        {
            var message = Json.Deserialize<T>(body.Span);
            return sp.GetRequiredService<THandler>().HandleAsync(message, ct);
        };
        return this;
    }
}

/// <summary>
/// Потребитель очереди сервиса. Очередь «quorum» с лимитом доставок: сообщение, которое не удаётся обработать,
/// после нескольких попыток уходит в dead-letter очередь, а не крутится бесконечно.
/// </summary>
public sealed class RabbitConsumerService(
    string serviceName,
    RabbitConsumerBuilder builder,
    RabbitConnection connection,
    IOptions<InfraOptions> infra,
    IServiceScopeFactory scopes,
    ILogger<RabbitConsumerService> log) : BackgroundService
{
    public const int DeliveryLimit = 5;
    public const ushort Prefetch = 16;

    public string Queue => infra.Value.Name(serviceName);
    public string DeadLetterQueue => Queue + ".dlq";

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await RunAsync(ct);
                return;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception e)
            {
                log.LogWarning(e, "RabbitMQ недоступен, повтор через 2 с");
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
            }
        }
    }

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, int> _failures = new();

    private async Task RunAsync(CancellationToken ct)
    {
        var conn = await connection.GetAsync(ct);
        // По умолчанию клиент обрабатывает сообщения канала строго по одному: пропускная способность = 1 / время обработки.
        // Параллелизм равен prefetch; порядок сообщений ОДНОГО заказа не важен, их сериализует блокировка строки в БД.
        var channel = await conn.CreateChannelAsync(new CreateChannelOptions(
            publisherConfirmationsEnabled: false, publisherConfirmationTrackingEnabled: false, consumerDispatchConcurrency: Prefetch), ct);
        await connection.DeclareExchangesAsync(channel, ct);

        await channel.QueueDeclareAsync(DeadLetterQueue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?> { ["x-queue-type"] = "quorum" }, cancellationToken: ct);
        // Обменник общий, поэтому ключ - имя очереди сервиса: сообщение попадает только в свою dead-letter очередь.
        await channel.QueueBindAsync(DeadLetterQueue, connection.DeadLetterExchange, Queue, cancellationToken: ct);

        await channel.QueueDeclareAsync(Queue, durable: true, exclusive: false, autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum",
                ["x-dead-letter-exchange"] = connection.DeadLetterExchange,
                ["x-dead-letter-routing-key"] = Queue,
                ["x-delivery-limit"] = DeliveryLimit,
            }, cancellationToken: ct);
        foreach (var type in builder.Routes.Keys)
            await channel.QueueBindAsync(Queue, connection.Exchange, type, cancellationToken: ct);

        await channel.BasicQosAsync(0, Prefetch, false, ct);
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.ReceivedAsync += (_, ea) => OnMessageAsync(channel, ea, ct);
        await channel.BasicConsumeAsync(Queue, autoAck: false, consumer, ct);

        log.LogInformation("Слушаю очередь {Queue}: {Types}", Queue, string.Join(", ", builder.Routes.Keys));
        await Task.Delay(Timeout.Infinite, ct);
    }

    private async Task OnMessageAsync(IChannel channel, BasicDeliverEventArgs ea, CancellationToken ct)
    {
        var type = ea.BasicProperties.Type ?? ea.RoutingKey;
        string? traceParent = null;
        if (ea.BasicProperties.Headers?.TryGetValue("traceparent", out var raw) == true && raw is byte[] bytes)
            traceParent = System.Text.Encoding.UTF8.GetString(bytes);

        using var activity = Telemetry.StartConsumer($"rabbitmq process {type}", traceParent);
        try
        {
            if (!builder.Routes.TryGetValue(type, out var route))
                throw new InvalidOperationException($"Нет обработчика для {type}");

            await using var scope = scopes.CreateAsyncScope();
            await route(scope.ServiceProvider, ea.Body, ct);
            await channel.BasicAckAsync(ea.DeliveryTag, false, ct);
        }
        catch (Exception e) when (!ct.IsCancellationRequested)
        {
            log.LogError(e, "Ошибка обработки {Type}; вернём в очередь (лимит доставок {Limit})", type, DeliveryLimit);
            activity?.SetStatus(ActivityStatusCode.Error, e.Message);
            // Кворумная очередь считает redelivery в заголовке x-delivery-count. Лимит проверяем сами: так поведение
            // не зависит от версии брокера. Исчерпали попытки - reject без requeue, и сообщение уходит в DLX/DLQ.
            long delivered = 0;
            if (ea.BasicProperties.Headers?.TryGetValue("x-delivery-count", out var count) == true)
                delivered = Convert.ToInt64(count);
            // Заголовка может не быть (зависит от версии брокера), поэтому ведём и свой счётчик по MessageId.
            var attempts = ea.BasicProperties.MessageId is { } id ? _failures.AddOrUpdate(id, 1, (_, n) => n + 1) : 1;
            var giveUp = Math.Max(delivered + 1, attempts) >= DeliveryLimit;
            if (giveUp && ea.BasicProperties.MessageId is { } done)
                _failures.TryRemove(done, out _);
            if (giveUp)
                log.LogError("Сообщение {Type} не обработано за {Limit} попыток: отправляем в dead-letter очередь", type, DeliveryLimit);
            else
                await Task.Delay(200, CancellationToken.None);
            await channel.BasicNackAsync(ea.DeliveryTag, false, requeue: !giveUp, CancellationToken.None);
        }
    }
}
