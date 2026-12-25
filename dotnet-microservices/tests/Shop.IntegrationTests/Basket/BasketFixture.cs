using Microsoft.Extensions.DependencyInjection;
using Shop.Basket;
using Shop.BuildingBlocks.Clients;
using Shop.Catalog;
using Shop.Contracts.Catalog;
using Shop.IntegrationTests.Infrastructure;

namespace Shop.IntegrationTests.Basket;

/// <summary>Корзина и настоящий каталог: Basket ходит в Catalog по gRPC (внутри процесса, через TestServer).</summary>
public sealed class BasketFixture : IAsyncLifetime
{
    public ShopInfra Infra { get; } = new();
    public ServiceFactory<CatalogApi> Catalog { get; private set; } = null!;
    public ServiceFactory<BasketApi> Basket { get; private set; } = null!;

    /// <summary>Вторая корзина, у которой каталог «лежит»: проверяем деградацию и 503.</summary>
    public ServiceFactory<BasketApi> BasketWithDeadCatalog { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Infra.InitializeAsync();
        Catalog = new ServiceFactory<CatalogApi>(Infra, "catalog");
        _ = Catalog.Server;
        Basket = new ServiceFactory<BasketApi>(Infra, "basket", configureServices: services =>
            services.AddGrpcClient<CatalogGrpc.CatalogGrpcClient>(o => o.Address = new Uri("http://catalog"))
                .ConfigurePrimaryHttpMessageHandler(() => Catalog.Server.CreateHandler()));
        BasketWithDeadCatalog = new ServiceFactory<BasketApi>(Infra, "basket", configureServices: services =>
            services.AddScoped<ICatalogClient, DeadCatalog>());
        _ = Basket.Server;
        _ = BasketWithDeadCatalog.Server;
    }

    public async Task DisposeAsync()
    {
        await BasketWithDeadCatalog.DisposeAsync();
        await Basket.DisposeAsync();
        await Catalog.DisposeAsync();
        await Infra.DisposeAsync();
    }

    private sealed class DeadCatalog : ICatalogClient
    {
        public Task<IReadOnlyDictionary<Guid, CatalogProduct>> GetProductsAsync(IEnumerable<Guid> ids, CancellationToken ct = default) =>
            throw new DownstreamUnavailableException("catalog", new Exception("тест: каталог лежит"));
    }
}
