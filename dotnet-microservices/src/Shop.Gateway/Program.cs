using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Security;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("gateway").AddShopAuth();
builder.Services.AddHealthChecks();

// Лимиты считаем по IP клиента (в боевой системе - по X-Forwarded-For от доверенного балансировщика).
// "auth" строже общего: подбор паролей - главная цель на входе.
var limits = builder.Configuration.GetSection("Gateway:RateLimit");
var perMinute = limits.GetValue("PerMinute", 600);
var authPerMinute = limits.GetValue("AuthPerMinute", 20);
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("general", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = perMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.AddPolicy("auth", http => RateLimitPartition.GetFixedWindowLimiter(
        http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = authPerMinute, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
    o.OnRejected = (ctx, _) =>
    {
        ctx.HttpContext.Response.Headers.RetryAfter = "60";
        return ValueTask.CompletedTask;
    };
});

// Маршрутизация и адреса сервисов - в конфигурации (ReverseProxy), кода здесь почти нет.
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
builder.Services.AddAuthorizationBuilder().AddPolicy("authenticated", p => p.RequireAuthenticatedUser());

var app = builder.Build();
app.Use(async (ctx, next) =>
{
    // Сквозной идентификатор запроса: клиент видит его в ответе, сервисы - в заголовке.
    var id = ctx.Request.Headers["X-Request-Id"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
    ctx.Request.Headers["X-Request-Id"] = id;
    ctx.Response.Headers["X-Request-Id"] = id;
    await next();
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapShopHealth();
app.MapReverseProxy();
app.Run();
