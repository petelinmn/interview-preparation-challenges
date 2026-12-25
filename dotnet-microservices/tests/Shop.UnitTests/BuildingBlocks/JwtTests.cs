using System.Security.Cryptography;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Shop.BuildingBlocks.Security;

namespace Shop.UnitTests.BuildingBlocks;

public class JwtTests
{
    private static readonly JwtOptions Options = new JwtOptions().WithDevKeysIfAllowed(false);

    private static TokenValidationParameters Parameters(DateTimeOffset now, string? audience = null)
    {
        var rsa = RSA.Create();
        rsa.ImportFromPem(Options.PublicKeyPem);
        return new TokenValidationParameters
        {
            ValidIssuer = Options.Issuer, ValidAudience = audience ?? Options.Audience,
            IssuerSigningKey = new RsaSecurityKey(rsa), ClockSkew = TimeSpan.Zero,
            LifetimeValidator = (nb, exp, _, _) => nb <= now.UtcDateTime && now.UtcDateTime < exp,
        };
    }

    [Fact]
    public async Task Token_RoundTrips_WithSubAndRoles()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-01-01T10:00:00Z"));
        var id = Guid.NewGuid();
        var token = new JwtTokenFactory(Options, time).Create(id, "a@b.c", [Roles.User, Roles.Admin]);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(time.GetUtcNow()));

        Assert.True(result.IsValid);
        Assert.Equal(id.ToString(), result.Claims["sub"]);
        Assert.Equal("a@b.c", result.Claims["email"]);
        var jwt = new JsonWebToken(token);
        Assert.Equal([Roles.User, Roles.Admin], jwt.GetPayloadValue<string[]>("role"));
    }

    [Fact]
    public async Task Token_Expires_AfterLifetime()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-01-01T10:00:00Z"));
        var token = new JwtTokenFactory(Options, time).Create(Guid.NewGuid(), "a@b.c", []);

        time.Advance(TimeSpan.FromMinutes(Options.LifetimeMinutes).Add(TimeSpan.FromSeconds(1)));
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(time.GetUtcNow()));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task WrongAudience_IsRejected()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-01-01T10:00:00Z"));
        var token = new JwtTokenFactory(Options, time).Create(Guid.NewGuid(), "a@b.c", []);

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(token, Parameters(time.GetUtcNow(), "other"));

        Assert.False(result.IsValid);
    }

    [Fact]
    public async Task TamperedPayload_IsRejected()
    {
        var time = new FakeTimeProvider(DateTimeOffset.Parse("2026-01-01T10:00:00Z"));
        var token = new JwtTokenFactory(Options, time).Create(Guid.NewGuid(), "a@b.c", [Roles.User]);
        var parts = token.Split('.');
        var forged = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("{\"sub\":\"x\",\"role\":[\"admin\"]}"))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        var result = await new JsonWebTokenHandler().ValidateTokenAsync($"{parts[0]}.{forged}.{parts[2]}", Parameters(time.GetUtcNow()));

        Assert.False(result.IsValid);
    }

    [Fact]
    public void Production_RequiresOwnKeys() =>
        Assert.Throws<InvalidOperationException>(() => new JwtOptions().WithDevKeysIfAllowed(isProduction: true));

    [Fact]
    public void Production_WithOwnPublicKey_DoesNotInjectDevPrivateKey()
    {
        var o = new JwtOptions { PublicKeyPem = Options.PublicKeyPem }.WithDevKeysIfAllowed(isProduction: true);
        Assert.Null(o.PrivateKeyPem);
    }

    [Fact]
    public void CreateWithoutPrivateKey_Throws() =>
        Assert.Throws<InvalidOperationException>(() =>
            new JwtTokenFactory(new JwtOptions { PublicKeyPem = Options.PublicKeyPem }).Create(Guid.NewGuid(), "a@b.c", []));
}
