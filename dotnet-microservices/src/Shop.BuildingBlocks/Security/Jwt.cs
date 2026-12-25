using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Shop.BuildingBlocks.Security;

public sealed class JwtOptions
{
    public string Issuer { get; set; } = "shop-identity";
    public string Audience { get; set; } = "shop";
    public string? PublicKeyPem { get; set; }
    public string? PrivateKeyPem { get; set; }
    public int LifetimeMinutes { get; set; } = 15;

    /// <summary>Учебные ключи подставляются только вне Production.</summary>
    public JwtOptions WithDevKeysIfAllowed(bool isProduction)
    {
        if (PublicKeyPem is null)
        {
            if (isProduction)
                throw new InvalidOperationException("Jwt:PublicKeyPem обязателен в Production");
            PublicKeyPem = DevKeys.PublicPem;
        }

        if (PrivateKeyPem is null && !isProduction)
            PrivateKeyPem = DevKeys.PrivatePem;
        return this;
    }

    public static JwtOptions From(IConfiguration cfg, bool isProduction) =>
        (cfg.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions()).WithDevKeysIfAllowed(isProduction);
}

public static class Roles
{
    public const string User = "user";
    public const string Admin = "admin";
}

/// <summary>Выпуск токенов. Используют Identity и тесты.</summary>
public sealed class JwtTokenFactory(JwtOptions options, TimeProvider? time = null)
{
    private readonly TimeProvider _time = time ?? TimeProvider.System;

    public string Create(Guid userId, string email, IEnumerable<string> roles)
    {
        if (options.PrivateKeyPem is null)
            throw new InvalidOperationException("Нет приватного ключа для подписи");
        var rsa = RSA.Create();
        rsa.ImportFromPem(options.PrivateKeyPem);
        var now = _time.GetUtcNow().UtcDateTime;

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(options.LifetimeMinutes),
            Claims = new Dictionary<string, object>
            {
                ["sub"] = userId.ToString(),
                ["email"] = email,
                ["role"] = roles.ToArray(),
            },
            SigningCredentials = new SigningCredentials(new RsaSecurityKey(rsa), SecurityAlgorithms.RsaSha256),
        };
        return new JsonWebTokenHandler().CreateToken(descriptor);
    }
}

public static class AuthExtensions
{
    public const string AdminPolicy = "admin";

    /// <summary>Проверка JWT по публичному ключу. Каждый сервис проверяет токен сам: Gateway — не единственная защита.</summary>
    public static WebApplicationBuilder AddShopAuth(this WebApplicationBuilder builder)
    {
        var jwt = JwtOptions.From(builder.Configuration, builder.Environment.IsProduction());
        var rsa = RSA.Create();
        rsa.ImportFromPem(jwt.PublicKeyPem);
        var key = new RsaSecurityKey(rsa);

        builder.Services.AddSingleton(jwt);
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer(o =>
        {
            o.MapInboundClaims = false;
            o.TokenValidationParameters = new TokenValidationParameters
            {
                ValidIssuer = jwt.Issuer,
                ValidAudience = jwt.Audience,
                IssuerSigningKey = key,
                ValidAlgorithms = [SecurityAlgorithms.RsaSha256],
                ClockSkew = TimeSpan.FromSeconds(30),
                NameClaimType = "sub",
                RoleClaimType = "role",
            };
        });
        builder.Services.AddAuthorizationBuilder()
            .AddPolicy(AdminPolicy, p => p.RequireRole(Roles.Admin));
        return builder;
    }

    public static Guid GetUserId(this System.Security.Claims.ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst("sub")?.Value, out var id) ? id : throw new UnauthorizedAccessException("Нет sub в токене");
}
