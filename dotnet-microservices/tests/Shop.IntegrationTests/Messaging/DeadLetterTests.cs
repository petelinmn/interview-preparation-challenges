using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shop.BuildingBlocks.Messaging;
using Shop.Contracts.Messages;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Messaging;

public class DeadLetterTests
{
    private sealed class Ignore<T> : IMessageHandler<T> where T : Message
    {
        public Task HandleAsync(T message, CancellationToken ct) => Task.CompletedTask;
    }

    [Fact]
    public async Task PoisonMessage_GoesOnlyToDeadLetterQueueOfItsOwnService()
    {
        var infra = new ShopInfra();
        await infra.InitializeAsync();
        try
        {
            var options = Options.Create(new InfraOptions { Prefix = infra.Prefix });
            await using var connection = new RabbitConnection(Options.Create(new RabbitOptions()), options);
            await using var services = new ServiceCollection()
                .AddScoped<Ignore<PaymentSucceeded>>().AddScoped<Ignore<PaymentFailed>>().BuildServiceProvider();

            RabbitConsumerService Consumer(string name, RabbitConsumerBuilder routes) => new(name, routes, connection, options,
                services.GetRequiredService<IServiceScopeFactory>(), NullLogger<RabbitConsumerService>.Instance);

            using var alpha = Consumer("alpha", new RabbitConsumerBuilder().On<PaymentSucceeded, Ignore<PaymentSucceeded>>());
            using var beta = Consumer("beta", new RabbitConsumerBuilder().On<PaymentFailed, Ignore<PaymentFailed>>());
            await using var probe = await RabbitProbe.StartAsync(infra);
            await alpha.StartAsync(CancellationToken.None);
            await beta.StartAsync(CancellationToken.None);
            await probe.WaitForConsumerAsync(alpha.Queue);
            await probe.WaitForConsumerAsync(beta.Queue);

            await probe.PublishRawAsync(nameof(PaymentSucceeded), "это не JSON");

            await Eventually.ConditionAsync(async () => await probe.QueueDepthAsync(alpha.DeadLetterQueue) == 1,
                "сообщение в dead-letter очереди своего сервиса", timeoutSeconds: 40);
            Assert.Equal(0u, await probe.QueueDepthAsync(beta.DeadLetterQueue));

            await alpha.StopAsync(CancellationToken.None);
            await beta.StopAsync(CancellationToken.None);
        }
        finally
        {
            await infra.DisposeAsync();
        }
    }
}
