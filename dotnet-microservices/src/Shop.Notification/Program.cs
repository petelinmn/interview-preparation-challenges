using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Messaging;
using Shop.BuildingBlocks.Security;
using Shop.Contracts.Messages;
using Shop.Notification.Features;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("notification").AddShopAuth();
builder.Services.AddShopMessaging(builder.Configuration);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<NotificationLog>();
builder.Services.AddHealthChecks();
builder.Services.AddScoped<OrderConfirmedHandler>();
builder.Services.AddScoped<OrderFailedHandler>();
builder.Services.AddRabbitConsumer("notification", b => b
    .On<OrderConfirmed, OrderConfirmedHandler>()
    .On<OrderFailed, OrderFailedHandler>());

var app = builder.Build();
app.UseAuthentication();
app.UseAuthorization();
app.MapShopHealth();
// Только свои уведомления (удобно для отладки и демонстрации).
app.MapGet("/notifications", (System.Security.Claims.ClaimsPrincipal user, NotificationLog log) => log.ForUser(user.GetUserId()))
    .RequireAuthorization();
app.Run();
