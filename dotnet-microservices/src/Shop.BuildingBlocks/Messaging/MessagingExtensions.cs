using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shop.BuildingBlocks.Messaging;

public static class MessagingExtensions
{
    /// <summary>Настройки, соединение и публикаторы. Брокеры подключаются лениво: на старте сервиса сеть не нужна.</summary>
    public static IServiceCollection AddShopMessaging(this IServiceCollection services, IConfiguration cfg)
    {
        services.Configure<InfraOptions>(cfg.GetSection("Infra"));
        services.Configure<RabbitOptions>(cfg.GetSection("Rabbit"));
        services.Configure<KafkaOptions>(cfg.GetSection("Kafka"));
        services.TryAddSingleton<RabbitConnection>();
        services.TryAddSingleton<IRabbitPublisher, RabbitPublisher>();
        services.TryAddSingleton<IKafkaPublisher, KafkaPublisher>();
        return services;
    }

    /// <summary>Фоновая публикация outbox для контекста TDb.</summary>
    public static IServiceCollection AddOutbox<TDb>(this IServiceCollection services) where TDb : DbContext =>
        services.AddHostedService<OutboxPublisher<TDb>>();

    /// <summary>Очередь сервиса RabbitMQ с обработчиками по типам сообщений.</summary>
    public static IServiceCollection AddRabbitConsumer(this IServiceCollection services, string serviceName,
        Action<RabbitConsumerBuilder> configure)
    {
        var builder = new RabbitConsumerBuilder();
        configure(builder);
        services.AddHostedService(sp => new RabbitConsumerService(serviceName, builder,
            sp.GetRequiredService<RabbitConnection>(), sp.GetRequiredService<IOptions<InfraOptions>>(),
            sp.GetRequiredService<IServiceScopeFactory>(), sp.GetRequiredService<ILogger<RabbitConsumerService>>()));
        return services;
    }

    /// <summary>Группа потребителей Kafka; обработчик регистрируется по ключу groupName.</summary>
    public static IServiceCollection AddKafkaConsumer<THandler>(this IServiceCollection services, string groupName,
        params string[] topics) where THandler : class, IKafkaHandler
    {
        services.AddKeyedScoped<IKafkaHandler, THandler>(groupName);
        services.AddHostedService(sp => new KafkaConsumerService(groupName, topics,
            sp.GetRequiredService<IOptions<KafkaOptions>>(), sp.GetRequiredService<IOptions<InfraOptions>>(),
            sp.GetRequiredService<IServiceScopeFactory>(), sp.GetRequiredService<ILogger<KafkaConsumerService>>()));
        return services;
    }
}
