using Shop.BuildingBlocks.Caching;
using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Catalog.Data;
using Shop.Catalog.Features;
using Shop.Contracts.Messages;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("catalog").AddShopAuth();
builder.AddShopDb<CatalogDb>("catalog");
builder.Services.AddShopMessaging(builder.Configuration).AddOutbox<CatalogDb>();
builder.Services.AddShopRedis(builder.Configuration);
builder.Services.AddScoped<ProductCache>();
builder.Services.AddScoped<ReserveStockHandler>();
builder.Services.AddScoped<ReleaseStockHandler>();
builder.Services.AddScoped<OrderConfirmedHandler>();
builder.Services.AddRabbitConsumer("catalog", b => b
    .On<ReserveStock, ReserveStockHandler>()
    .On<ReleaseStock, ReleaseStockHandler>()
    .On<OrderConfirmed, OrderConfirmedHandler>());
builder.Services.AddGrpc();

var app = builder.Build();
await app.Services.EnsureDatabaseAsync<CatalogDb>();

app.UseAuthentication();
app.UseAuthorization();
app.MapShopHealth();
app.MapGrpcService<CatalogGrpcService>();
app.MapProductEndpoints();
app.Run();
