using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shop.BuildingBlocks.Messaging;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Messaging;

public class KafkaConsumerTests
{
    private sealed class Recorder : IKafkaHandler
    {
        public ConcurrentQueue<string> Handled { get; } = new();
        public int PoisonAttempts;

        public Task HandleAsync(string topic, string key, string type, string payload, CancellationToken ct)
        {
            if (type == "Poison")
            {
                Interlocked.Increment(ref PoisonAttempts);
                throw new PoisonMessageException("плохое сообщение");
            }

            Handled.Enqueue(type);
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task PoisonMessage_IsSkippedOnce_AndPartitionKeepsMoving()
    {
        var infra = new ShopInfra();
        await infra.InitializeAsync();
        try
        {
            var options = Options.Create(new InfraOptions { Prefix = infra.Prefix });
            var recorder = new Recorder();
            await using var services = new ServiceCollection().AddKeyedSingleton<IKafkaHandler>("group", recorder).BuildServiceProvider();
            using var publisher = new KafkaPublisher(Options.Create(new KafkaOptions()), options);
            foreach (var type in new[] { "Poison", "Good" })   // один ключ - одна партиция, порядок сохраняется
                await publisher.PublishAsync("events", "key", Guid.NewGuid(), type, "{}", null);

            using var consumer = new KafkaConsumerService("group", ["events"], Options.Create(new KafkaOptions()), options,
                services.GetRequiredService<IServiceScopeFactory>(), NullLogger<KafkaConsumerService>.Instance);
            await consumer.StartAsync(CancellationToken.None);

            await Eventually.ConditionAsync(() => Task.FromResult(recorder.Handled.Contains("Good")), "следующее сообщение", 40);
            Assert.Equal(1, recorder.PoisonAttempts);

            await consumer.StopAsync(CancellationToken.None);
        }
        finally
        {
            await infra.DisposeAsync();
        }
    }
}
