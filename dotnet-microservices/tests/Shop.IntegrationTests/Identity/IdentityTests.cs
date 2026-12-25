using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using Shop.Catalog;
using Shop.Identity;
using Shop.Identity.Features;
using Shop.IntegrationTests.Infrastructure;
using Xunit;

namespace Shop.IntegrationTests.Identity;

public sealed class IdentityFixture : IAsyncLifetime
{
    public ShopInfra Infra { get; } = new();
    public ServiceFactory<IdentityApi> Identity { get; private set; } = null!;
    public ServiceFactory<CatalogApi> Catalog { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Infra.InitializeAsync();
        Identity = new ServiceFactory<IdentityApi>(Infra, "identity",
            new Dictionary<string, string?> { ["Admin:Email"] = "Boss@Shop.Test", ["Admin:Password"] = "boss-password-1" });
        Catalog = new ServiceFactory<CatalogApi>(Infra, "catalog");
        _ = Identity.Server;
        _ = Catalog.Server;
    }

    public async Task DisposeAsync()
    {
        await Catalog.DisposeAsync();
        await Identity.DisposeAsync();
        await Infra.DisposeAsync();
    }
}

public class IdentityTests(IdentityFixture f) : IClassFixture<IdentityFixture>
{
    private static string Email() => $"u{Guid.NewGuid():N}@shop.test"[..20] + "@shop.test";

    private HttpClient Http() => f.Identity.CreateClient();

    private static async Task<TokenResponse> Body(HttpResponseMessage r) => (await r.Content.ReadFromJsonAsync<TokenResponse>())!;

    [Fact]
    public async Task Register_ReturnsToken_WithUserRole()
    {
        var response = await Http().PostAsJsonAsync("/auth/register", new Credential(Email(), "password-1"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var token = await Body(response);
        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal(["user"], token.Roles);
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(token.AccessToken);
        Assert.Equal(token.UserId.ToString(), jwt.Subject);
        Assert.Equal("RS256", jwt.Header.Alg);
    }

    [Fact]
    public async Task Register_SameEmailTwice_IsConflict_EvenWithDifferentCase()
    {
        var email = Email();
        Assert.Equal(HttpStatusCode.Created, (await Http().PostAsJsonAsync("/auth/register", new Credential(email, "password-1"))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Http().PostAsJsonAsync("/auth/register", new Credential(email.ToUpperInvariant(), "password-2"))).StatusCode);
    }

    [Fact]
    public async Task Register_ParallelSameEmail_ExactlyOneWins()
    {
        var email = Email();
        var results = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ =>
            Http().PostAsJsonAsync("/auth/register", new Credential(email, "password-1"))));
        Assert.Equal(1, results.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(5, results.Count(r => r.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("плохой", "password-1")]
    [InlineData("a@b.test", "short")]
    public async Task Register_InvalidInput_Is400(string email, string password) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await Http().PostAsJsonAsync("/auth/register", new Credential(email, password))).StatusCode);

    [Fact]
    public async Task Login_WithRightPassword_ReturnsWorkingToken()
    {
        var email = Email();
        await Http().PostAsJsonAsync("/auth/register", new Credential(email, "password-1"));

        var login = await Http().PostAsJsonAsync("/auth/login", new Credential(email.ToUpperInvariant(), "password-1"));

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var me = await Http().WithToken((await Body(login)).AccessToken).GetFromJsonAsync<Dictionary<string, object>>("/auth/me");
        Assert.Equal(email, me!["email"]?.ToString());
    }

    [Fact]
    public async Task Login_UnknownEmail_And_WrongPassword_LookTheSame()
    {
        var email = Email();
        await Http().PostAsJsonAsync("/auth/register", new Credential(email, "password-1"));

        var wrongPassword = await Http().PostAsJsonAsync("/auth/login", new Credential(email, "password-2"));
        var unknown = await Http().PostAsJsonAsync("/auth/login", new Credential("nobody@shop.test", "password-1"));

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknown.StatusCode);
        Assert.Equal(await wrongPassword.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Me_WithoutToken_Is401() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await Http().GetAsync("/auth/me")).StatusCode);

    [Fact]
    public async Task SeededAdmin_CanLogin_AndTokenOpensAdminEndpointsInOtherServices()
    {
        var login = await Http().PostAsJsonAsync("/auth/login", new Credential("boss@shop.test", "boss-password-1"));
        var admin = await Body(login);
        Assert.Contains("admin", admin.Roles);

        // Токен выпущен Identity, а проверяет его Catalog - только по публичному ключу, без обращения к Identity.
        var created = await f.Catalog.CreateClient().WithToken(admin.AccessToken)
            .PostAsJsonAsync("/products", new { sku = "ID-" + Guid.NewGuid().ToString("N")[..6], name = "Тест", description = "", price = 10m, stock = 1 });
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
    }

    [Fact]
    public async Task OrdinaryUserToken_IsForbiddenOnAdminEndpoints()
    {
        var user = await Body(await Http().PostAsJsonAsync("/auth/register", new Credential(Email(), "password-1")));

        var response = await f.Catalog.CreateClient().WithToken(user.AccessToken)
            .PostAsJsonAsync("/products", new { sku = "X", name = "Тест", description = "", price = 10m, stock = 1 });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task OnlyAdmin_CanGrantRoles()
    {
        var user = await Body(await Http().PostAsJsonAsync("/auth/register", new Credential(Email(), "password-1")));
        var admin = await Body(await Http().PostAsJsonAsync("/auth/login", new Credential("boss@shop.test", "boss-password-1")));

        Assert.Equal(HttpStatusCode.Forbidden, (await Http().WithToken(user.AccessToken).PutAsync($"/auth/users/{user.UserId}/roles/admin", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Http().WithToken(admin.AccessToken).PutAsync($"/auth/users/{user.UserId}/roles/admin", null)).StatusCode);

        // новые права появятся в токене после повторного входа
        var relogin = await Body(await Http().PostAsJsonAsync("/auth/login", new Credential(user.Email, "password-1")));
        Assert.Contains("admin", relogin.Roles);
    }
}
