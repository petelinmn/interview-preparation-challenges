using Shop.BuildingBlocks.Hosting;
using Shop.BuildingBlocks.Security;
using Shop.Identity.Data;
using Shop.Identity.Features;

var builder = WebApplication.CreateBuilder(args);
builder.AddShopObservability("identity").AddShopAuth();
builder.AddShopDb<IdentityDb>("identity");
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton(sp => new JwtTokenFactory(sp.GetRequiredService<JwtOptions>(), sp.GetRequiredService<TimeProvider>()));
builder.Services.Configure<AdminSeedOptions>(builder.Configuration.GetSection("Admin"));

var app = builder.Build();
await app.Services.EnsureDatabaseAsync<IdentityDb>();
await AuthEndpoints.SeedAdminAsync(app.Services);

app.UseAuthentication();
app.UseAuthorization();
app.MapShopHealth();
app.MapAuthEndpoints();
app.Run();
