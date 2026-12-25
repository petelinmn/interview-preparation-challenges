using Grpc.Core;
using Grpc.Net.Client.Configuration;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Shop.Contracts.Basket;
using Shop.Contracts.Catalog;

namespace Shop.BuildingBlocks.Clients;

/// <summary>Соседний сервис недоступен или не ответил вовремя. Вызывающий решает: деградировать или вернуть 503.</summary>
public sealed class DownstreamUnavailableException(string service, Exception inner)
    : Exception($"Сервис {service} недоступен: {inner.Message}", inner)
{
    public string Service { get; } = service;
}

public sealed record CatalogProduct(Guid Id, string Sku, string Name, long PriceCents, int Available);

public interface ICatalogClient
{
    /// <summary>Отсутствующие товары в результат не попадают.</summary>
    Task<IReadOnlyDictionary<Guid, CatalogProduct>> GetProductsAsync(IEnumerable<Guid> ids, CancellationToken ct = default);
}

public interface IBasketClient
{
    Task<IReadOnlyDictionary<Guid, int>> GetBasketAsync(Guid userId, CancellationToken ct = default);
    Task ClearBasketAsync(Guid userId, CancellationToken ct = default);
}

public sealed class CatalogClient(CatalogGrpc.CatalogGrpcClient grpc) : ICatalogClient
{
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);
    private const int Chunk = 200;   // лимит сервера на один запрос

    public async Task<IReadOnlyDictionary<Guid, CatalogProduct>> GetProductsAsync(IEnumerable<Guid> ids, CancellationToken ct = default)
    {
        var result = new Dictionary<Guid, CatalogProduct>();
        try
        {
            foreach (var chunk in ids.Distinct().Chunk(Chunk))
            {
                var request = new GetProductsRequest();
                request.Ids.AddRange(chunk.Select(i => i.ToString()));
                var reply = await grpc.GetProductsAsync(request, deadline: DateTime.UtcNow.Add(Deadline), cancellationToken: ct);
                foreach (var p in reply.Products)
                    result[Guid.Parse(p.Id)] = new CatalogProduct(Guid.Parse(p.Id), p.Sku, p.Name, p.PriceCents, p.Available);
            }
        }
        catch (RpcException e) when (e.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            throw new DownstreamUnavailableException("catalog", e);
        }

        return result;
    }
}

public sealed class BasketClient(BasketGrpc.BasketGrpcClient grpc) : IBasketClient
{
    public static readonly TimeSpan Deadline = TimeSpan.FromSeconds(3);

    public async Task<IReadOnlyDictionary<Guid, int>> GetBasketAsync(Guid userId, CancellationToken ct = default)
    {
        try
        {
            var reply = await grpc.GetBasketAsync(new GetBasketRequest { UserId = userId.ToString() },
                deadline: DateTime.UtcNow.Add(Deadline), cancellationToken: ct);
            return reply.Lines.ToDictionary(l => Guid.Parse(l.ProductId), l => l.Quantity);
        }
        catch (RpcException e) when (e.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            throw new DownstreamUnavailableException("basket", e);
        }
    }

    public async Task ClearBasketAsync(Guid userId, CancellationToken ct = default)
    {
        try
        {
            await grpc.ClearBasketAsync(new ClearBasketRequest { UserId = userId.ToString() },
                deadline: DateTime.UtcNow.Add(Deadline), cancellationToken: ct);
        }
        catch (RpcException e) when (e.StatusCode is StatusCode.Unavailable or StatusCode.DeadlineExceeded)
        {
            throw new DownstreamUnavailableException("basket", e);
        }
    }
}

public static class ClientExtensions
{
    /// <summary>Повторы на уровне gRPC: только для временной недоступности, с нарастающей паузой.</summary>
    private static void Retry(Grpc.Net.Client.GrpcChannelOptions o) =>
        o.ServiceConfig = new ServiceConfig
        {
            MethodConfigs =
            {
                new MethodConfig
                {
                    Names = { MethodName.Default },
                    RetryPolicy = new RetryPolicy
                    {
                        MaxAttempts = 3,
                        InitialBackoff = TimeSpan.FromMilliseconds(100),
                        MaxBackoff = TimeSpan.FromSeconds(1),
                        BackoffMultiplier = 2,
                        RetryableStatusCodes = { StatusCode.Unavailable },
                    },
                },
            },
        };

    public static IServiceCollection AddCatalogClient(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddGrpcClient<CatalogGrpc.CatalogGrpcClient>(o =>
                o.Address = new Uri(cfg["Services:CatalogGrpc"] ?? "http://localhost:5012"))
            .ConfigureChannel(Retry);
        services.AddScoped<ICatalogClient, CatalogClient>();
        return services;
    }

    public static IServiceCollection AddBasketClient(this IServiceCollection services, IConfiguration cfg)
    {
        services.AddGrpcClient<BasketGrpc.BasketGrpcClient>(o =>
                o.Address = new Uri(cfg["Services:BasketGrpc"] ?? "http://localhost:5013"))
            .ConfigureChannel(Retry);
        services.AddScoped<IBasketClient, BasketClient>();
        return services;
    }
}
