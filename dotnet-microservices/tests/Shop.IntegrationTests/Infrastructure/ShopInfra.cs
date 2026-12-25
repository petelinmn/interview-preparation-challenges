using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using Confluent.Kafka;
using Confluent.Kafka.Admin;
using Npgsql;
using StackExchange.Redis;

namespace Shop.IntegrationTests.Infrastructure;

/// <summary>
/// Изолированный «срез» общей инфраструктуры из docker compose на один тестовый класс: свои базы PostgreSQL,
/// свои очереди, темы, индексы и ключи (всё с уникальным префиксом). После тестов всё удаляется.
/// Перед запуском: docker compose -f infra/docker-compose.yml up -d
/// </summary>
public sealed class ShopInfra : IAsyncLifetime
{
    public static readonly string[] Services =
        ["catalog", "basket", "ordering", "payment", "identity", "search", "notification"];

    public string Id { get; } = Guid.NewGuid().ToString("N")[..8];
    public string Prefix => $"t{Id}_";

    public const string PgHost = "localhost";
    public const int PgPort = 55432;
    public const string RabbitHost = "localhost";
    public const int RabbitPort = 55672;
    public const int RabbitMgmtPort = 55673;
    public const string KafkaBootstrap = "127.0.0.1:59092";
    public const string RedisEndpoint = "127.0.0.1:56379";
    public const string OpenSearchUrl = "http://127.0.0.1:59200";

    public string DbName(string service) => $"{service}_{Id}";

    public string DbConnection(string service) =>
        $"Host={PgHost};Port={PgPort};Database={DbName(service)};Username=shop;Password=shop_pwd;Maximum Pool Size=40";

    /// <summary>Настройки, которые переопределяют appsettings сервиса.</summary>
    public Dictionary<string, string?> Settings(string service) => new()
    {
        ["Infra:Prefix"] = Prefix,
        ["Infra:OutboxPollMs"] = "50",
        [$"ConnectionStrings:Db"] = DbConnection(service),
        ["ConnectionStrings:Redis"] = RedisEndpoint,
        ["Rabbit:Host"] = RabbitHost,
        ["Rabbit:Port"] = RabbitPort.ToString(),
        ["Kafka:BootstrapServers"] = KafkaBootstrap,
        ["OpenSearch:Url"] = OpenSearchUrl,
        ["Otlp:Endpoint"] = "",
    };

    public async Task InitializeAsync()
    {
        foreach (var (name, port) in new[]
                 {
                     ("PostgreSQL", PgPort), ("RabbitMQ", RabbitPort), ("Kafka", 59092), ("Redis", 56379), ("OpenSearch", 59200),
                 })
        {
            using var tcp = new TcpClient();
            try
            {
                await tcp.ConnectAsync("localhost", port).WaitAsync(TimeSpan.FromSeconds(3));
            }
            catch (Exception e)
            {
                throw new InvalidOperationException(
                    $"{name} недоступен на localhost:{port}. Подними инфраструктуру: " +
                    "docker compose -f infra/docker-compose.yml up -d (из dotnet-microservices/)", e);
            }
        }
    }

    public async Task DisposeAsync()
    {
        // Каждый шаг уборки независим: сбой одного не мешает остальным.
        await Safe(DropDatabasesAsync);
        await Safe(DeleteRabbitAsync);
        await Safe(DeleteKafkaTopicsAsync);
        await Safe(DeleteRedisKeysAsync);
        await Safe(DeleteOpenSearchIndicesAsync);
    }

    private static async Task Safe(Func<Task> step)
    {
        try { await step(); }
        catch (Exception e) { Console.WriteLine($"Уборка пропущена: {e.Message}"); }
    }

    private async Task DropDatabasesAsync()
    {
        NpgsqlConnection.ClearAllPools();
        await using var conn = new NpgsqlConnection($"Host={PgHost};Port={PgPort};Database=postgres;Username=shop;Password=shop_pwd");
        await conn.OpenAsync();
        foreach (var s in Services)
        {
            await using var cmd = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{DbName(s)}\" WITH (FORCE)", conn);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private async Task DeleteRabbitAsync()
    {
        using var http = new HttpClient { BaseAddress = new Uri($"http://localhost:{RabbitMgmtPort}") };
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes("shop:shop_pwd")));
        using var queues = JsonDocument.Parse(await http.GetStringAsync("/api/queues/%2F"));
        foreach (var q in queues.RootElement.EnumerateArray())
        {
            var name = q.GetProperty("name").GetString()!;
            if (name.StartsWith(Prefix))
                await http.DeleteAsync($"/api/queues/%2F/{Uri.EscapeDataString(name)}");
        }

        using var exchanges = JsonDocument.Parse(await http.GetStringAsync("/api/exchanges/%2F"));
        foreach (var x in exchanges.RootElement.EnumerateArray())
        {
            var name = x.GetProperty("name").GetString()!;
            if (name.StartsWith(Prefix))
                await http.DeleteAsync($"/api/exchanges/%2F/{Uri.EscapeDataString(name)}");
        }
    }

    private async Task DeleteKafkaTopicsAsync()
    {
        using var admin = new AdminClientBuilder(new AdminClientConfig { BootstrapServers = KafkaBootstrap }).Build();
        var topics = admin.GetMetadata(TimeSpan.FromSeconds(5)).Topics.Select(t => t.Topic).Where(t => t.StartsWith(Prefix)).ToList();
        if (topics.Count > 0)
            await admin.DeleteTopicsAsync(topics);
        var groups = admin.ListConsumerGroupsAsync().GetAwaiter().GetResult().Valid.Select(g => g.GroupId)
            .Where(g => g.StartsWith(Prefix)).ToList();
        if (groups.Count > 0)
            await admin.DeleteGroupsAsync(groups);
    }

    private async Task DeleteRedisKeysAsync()
    {
        await using var mux = await ConnectionMultiplexer.ConnectAsync(RedisEndpoint);
        var server = mux.GetServer(mux.GetEndPoints()[0]);
        var db = mux.GetDatabase();
        foreach (var key in server.Keys(pattern: Prefix + "*"))
            await db.KeyDeleteAsync(key);
    }

    private async Task DeleteOpenSearchIndicesAsync()
    {
        using var http = new HttpClient { BaseAddress = new Uri(OpenSearchUrl) };
        using var indices = JsonDocument.Parse(await http.GetStringAsync($"/_cat/indices/{Prefix}*?format=json"));
        foreach (var i in indices.RootElement.EnumerateArray())
            await http.DeleteAsync("/" + i.GetProperty("index").GetString());
    }
}
