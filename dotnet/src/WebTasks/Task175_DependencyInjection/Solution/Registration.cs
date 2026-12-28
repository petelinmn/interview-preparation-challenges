namespace WebTasks.Task175_DependencyInjection.Solution;

// Captive dependency: singleton, получивший scoped-сервис в конструктор, держит
// его вечно (для DbContext это утечка и гонки). Решение — IServiceScopeFactory
// и новый scope на каждую операцию.
// AddSingleton(new AuditLog()) контейнер не закроет: он не создавал экземпляр.

public interface IRequestContext { Guid Id { get; } }
public sealed class RequestContext : IRequestContext { public Guid Id { get; } = Guid.NewGuid(); }

public interface IDiscountRule;
public sealed class VipRule : IDiscountRule;
public sealed class BulkRule : IDiscountRule;

public sealed class PriceCalculator(IEnumerable<IDiscountRule> rules)
{
    public int Rules { get; } = rules.Count();
}

public sealed class AuditLog : IDisposable
{
    public bool Disposed { get; private set; }
    public void Dispose() => Disposed = true;
}

public interface IRepository { Guid Load(); }

public sealed class Repository : IRepository, IDisposable
{
    private readonly Guid _id = Guid.NewGuid();
    private bool _disposed;

    /// <summary>Возвращает идентификатор экземпляра; после Dispose падает.</summary>
    public Guid Load()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return _id;
    }

    public void Dispose() => _disposed = true;
}

public sealed class ReportCache(IServiceScopeFactory scopes)
{
    public Guid Load()
    {
        using var scope = scopes.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IRepository>().Load();
    }
}

public static class Registration
{
    public static IServiceCollection AddOrdering(this IServiceCollection services) => services
        .AddScoped<IRequestContext, RequestContext>()
        .AddScoped<IRepository, Repository>()
        .AddTransient<IDiscountRule, VipRule>()
        .AddTransient<IDiscountRule, BulkRule>()
        .AddTransient<PriceCalculator>()
        .AddSingleton<AuditLog>()
        .AddSingleton<ReportCache>();
}
