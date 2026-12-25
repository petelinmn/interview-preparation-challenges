using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Shop.BuildingBlocks.Security;
using Shop.Identity.Data;
using Shop.Identity.Domain;

namespace Shop.Identity.Features;

public sealed record Credential(string? Email, string? Password);

public sealed record TokenResponse(string AccessToken, string TokenType, int ExpiresInSeconds, Guid UserId, string Email, string[] Roles);

public sealed class AdminSeedOptions
{
    public string? Email { get; set; }
    public string? Password { get; set; }
}

public static class AuthEndpoints
{
    // Хэш несуществующего пользователя: логин с неизвестным email тратит столько же времени, сколько с неверным паролем.
    private static readonly string DummyHash = PasswordHasher.Hash("dummy-password-for-timing");

    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var g = app.MapGroup("/auth");

        g.MapPost("/register", async (Credential c, IdentityDb db, JwtTokenFactory tokens, JwtOptions jwt, TimeProvider time, CancellationToken ct) =>
        {
            if (Credentials.Validate(c.Email, c.Password) is { } error)
                return Results.Problem(error, statusCode: 400);

            var user = new User
            {
                Id = Guid.CreateVersion7(), Email = Credentials.NormalizeEmail(c.Email!), Roles = Roles.User,
                PasswordHash = PasswordHasher.Hash(c.Password!), CreatedAt = time.GetUtcNow(),
            };
            db.Users.Add(user);
            try
            {
                await db.SaveChangesAsync(ct);
            }
            catch (DbUpdateException e) when (e.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
            {
                return Results.Problem("Пользователь с таким email уже есть", statusCode: 409);
            }

            return Results.Created($"/auth/me", Issue(user, tokens, jwt));
        });

        g.MapPost("/login", async (Credential c, IdentityDb db, JwtTokenFactory tokens, JwtOptions jwt, CancellationToken ct) =>
        {
            var email = string.IsNullOrWhiteSpace(c.Email) ? "" : Credentials.NormalizeEmail(c.Email);
            var user = await db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Email == email, ct);
            var ok = PasswordHasher.Verify(c.Password ?? "", user?.PasswordHash ?? DummyHash) && user is not null;
            // Одинаковый ответ на «нет такого email» и «неверный пароль»: не подсказываем, какие адреса зарегистрированы.
            return ok ? Results.Ok(Issue(user!, tokens, jwt)) : Results.Problem("Неверный email или пароль", statusCode: 401);
        });

        g.MapGet("/me", (ClaimsPrincipal p) => new
        {
            userId = p.GetUserId(), email = p.FindFirstValue("email"), roles = p.FindAll("role").Select(r => r.Value).ToArray(),
        }).RequireAuthorization();

        // Админ назначает роли: пример авторизации по роли.
        g.MapPut("/users/{id:guid}/roles/{role}", async (Guid id, string role, IdentityDb db, CancellationToken ct) =>
        {
            if (role is not (Roles.User or Roles.Admin))
                return Results.Problem("Неизвестная роль", statusCode: 400);
            var user = await db.Users.FindAsync([id], ct);
            if (user is null) return Results.NotFound();
            user.Roles = string.Join(',', user.RoleList.Append(role).Distinct());
            await db.SaveChangesAsync(ct);
            return Results.NoContent();
        }).RequireAuthorization(AuthExtensions.AdminPolicy);
    }

    private static TokenResponse Issue(User user, JwtTokenFactory tokens, JwtOptions jwt) =>
        new(tokens.Create(user.Id, user.Email, user.RoleList), "Bearer", jwt.LifetimeMinutes * 60, user.Id, user.Email, user.RoleList.ToArray());

    /// <summary>Создаёт администратора из конфигурации, если его ещё нет. Пароль берут из секретов, а не из репозитория.</summary>
    public static async Task SeedAdminAsync(IServiceProvider sp)
    {
        var opts = sp.GetRequiredService<Microsoft.Extensions.Options.IOptions<AdminSeedOptions>>().Value;
        if (string.IsNullOrWhiteSpace(opts.Email) || string.IsNullOrWhiteSpace(opts.Password)) return;
        await using var scope = sp.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<IdentityDb>();
        var email = Credentials.NormalizeEmail(opts.Email);
        if (await db.Users.AnyAsync(u => u.Email == email)) return;
        db.Users.Add(new User
        {
            Id = Guid.CreateVersion7(), Email = email, Roles = $"{Roles.User},{Roles.Admin}",
            PasswordHash = PasswordHasher.Hash(opts.Password), CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }
}
