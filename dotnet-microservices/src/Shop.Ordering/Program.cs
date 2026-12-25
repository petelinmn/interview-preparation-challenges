using Shop.BuildingBlocks.Clients;
using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Contracts.Messages;
using Shop.Ordering.Data;
using Shop.Ordering.Features;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("ordering").AddShopAuth();
builder.AddShopDb<OrderingDb>("ordering");
builder.Services.AddShopMessaging(builder.Configuration).AddOutbox<OrderingDb>();
builder.Services.AddCatalogClient(builder.Configuration).AddBasketClient(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.Configure<SweeperOptions>(builder.Configuration.GetSection("Sweeper"));
builder.Services.AddSingleton<StuckOrderSweeper>();
builder.Services.AddHostedService(sp => sp.GetRequiredService<StuckOrderSweeper>());
builder.Services.AddScoped<OrderSaga>();
builder.Services.AddScoped<StockReservedHandler>();
builder.Services.AddScoped<StockRejectedHandler>();
builder.Services.AddScoped<PaymentSucceededHandler>();
builder.Services.AddScoped<PaymentFailedHandler>();
builder.Services.AddRabbitConsumer("ordering", b => b
    .On<StockReserved, StockReservedHandler>()
    .On<StockRejected, StockRejectedHandler>()
    .On<PaymentSucceeded, PaymentSucceededHandler>()
    .On<PaymentFailed, PaymentFailedHandler>());

var app = builder.Build();
await app.Services.EnsureDatabaseAsync<OrderingDb>();

app.UseAuthentication();
app.UseAuthorization();
app.MapShopHealth();
app.MapOrderEndpoints();
app.Run();
