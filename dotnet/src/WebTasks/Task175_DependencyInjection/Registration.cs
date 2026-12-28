namespace WebTasks.Task175_DependencyInjection;

// ============================================================================
// Задача 175: время жизни сервисов в DI
// ============================================================================
//
// AddOrdering регистрирует сервисы так, чтобы контейнер собирался с проверками
// ValidateScopes и ValidateOnBuild:
//   • IRequestContext — один на запрос (scope).
//   • IDiscountRule — обе реализации (VipRule, BulkRule), доступны списком.
//   • PriceCalculator — новый экземпляр при каждом запросе из контейнера.
//   • AuditLog — один на приложение и Disposable: контейнер должен его закрыть.
//   • ReportCache — один на приложение, но читает IRepository, который живёт
//     в scope (как DbContext). Нельзя держать репозиторий в поле.
//     Допиши ReportCache.Load.
// Repository регистрируется как IRepository.
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task175_"
// ============================================================================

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

public sealed class ReportCache
{
    // Добавь конструктор с нужной зависимостью.

    public Guid Load() => throw new NotImplementedException();
}

public static class Registration
{
    public static IServiceCollection AddOrdering(this IServiceCollection services) =>
        throw new NotImplementedException();
}
