using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Shop.BuildingBlocks.Messaging;

namespace Shop.BuildingBlocks.Hosting;

public static class ShopDefaults
{
    /// <summary>
    /// Трассы, метрики и логи через OpenTelemetry. Экспорт включается, если задан Otlp:Endpoint
    /// (или переменная OTEL_EXPORTER_OTLP_ENDPOINT); без него приложение просто работает.
    /// </summary>
    public static WebApplicationBuilder AddShopObservability(this WebApplicationBuilder builder, string serviceName)
    {
        var endpoint = builder.Configuration["Otlp:Endpoint"] ?? builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];
        if (string.IsNullOrWhiteSpace(endpoint))
            endpoint = null;
        var resource = ResourceBuilder.CreateDefault().AddService(serviceName);

        builder.Logging.AddOpenTelemetry(o =>
        {
            o.SetResourceBuilder(resource);
            o.IncludeFormattedMessage = true;
            if (endpoint is not null)
                o.AddOtlpExporter(e => e.Endpoint = new Uri(endpoint));
        });

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(r => r.AddService(serviceName))
            .WithTracing(t =>
            {
                t.AddAspNetCoreInstrumentation(o => o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/health"))
                    .AddHttpClientInstrumentation()
                    .AddGrpcClientInstrumentation()
                    .AddSource("Npgsql")
                    .AddSource(Telemetry.SourceName);
                if (endpoint is not null)
                    t.AddOtlpExporter(e => e.Endpoint = new Uri(endpoint));
            })
            .WithMetrics(m =>
            {
                m.AddAspNetCoreInstrumentation().AddHttpClientInstrumentation().AddRuntimeInstrumentation();
                if (endpoint is not null)
                    m.AddOtlpExporter(e => e.Endpoint = new Uri(endpoint));
            });
        return builder;
    }

    /// <summary>Контекст EF Core с PostgreSQL. Строка подключения: ConnectionStrings:Db.</summary>
    public static IServiceCollection AddShopDb<TDb>(this WebApplicationBuilder builder, string defaultDatabase)
        where TDb : DbContext
    {
        var cs = builder.Configuration.GetConnectionString("Db")
                 ?? $"Host=localhost;Port=55432;Database={defaultDatabase};Username=shop;Password=shop_pwd";
        // Пул Npgsql по умолчанию - 100 соединений на процесс. Несколько сервисов с таким пулом исчерпывают max_connections
        // сервера под нагрузкой, поэтому ограничиваем явно (если строка подключения не задаёт своё значение).
        if (!cs.Contains("Maximum Pool Size", StringComparison.OrdinalIgnoreCase))
            cs += ";Maximum Pool Size=30";
        builder.Services.AddDbContext<TDb>(o => o.UseNpgsql(cs));
        builder.Services.AddHealthChecks().AddDbContextCheck<TDb>(tags: ["ready"]);
        return builder.Services;
    }

    /// <summary>/health/live — процесс жив; /health/ready — доступны зависимости (БД).</summary>
    public static void MapShopHealth(this IEndpointRouteBuilder app)
    {
        app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false });
        app.MapHealthChecks("/health/ready", new HealthCheckOptions { Predicate = r => r.Tags.Contains("ready") });
    }

    /// <summary>Создаёт схему при старте. В боевой системе вместо этого — миграции (dotnet ef migrations).</summary>
    public static async Task EnsureDatabaseAsync<TDb>(this IServiceProvider sp) where TDb : DbContext
    {
        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<TDb>();
        await db.Database.EnsureCreatedAsync();
    }
}
