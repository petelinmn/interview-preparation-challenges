using Shop.Basket.Data;
using Shop.Basket.Features;
using Shop.BuildingBlocks.Caching;
using Shop.BuildingBlocks.Clients;
using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("basket").AddShopAuth();
builder.Services.Configure<InfraOptions>(builder.Configuration.GetSection("Infra"));
builder.Services.AddShopRedis(builder.Configuration);
builder.Services.AddSingleton<IBasketStore, RedisBasketStore>();
builder.Services.AddCatalogClient(builder.Configuration);
builder.Services.AddGrpc();
builder.Services.AddHealthChecks().AddCheck<RedisHealthCheck>("redis", tags: ["ready"]);

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapShopHealth();
app.MapGrpcService<BasketGrpcService>();
app.MapBasketEndpoints();
app.Run();
