using WebTasks.Task175_DependencyInjection;

namespace WebTasks.Tests;

public class Task175_RegistrationTests
{
    private const int TimeoutMs = 10_000;

    private static ServiceProvider Build() => new ServiceCollection().AddOrdering()
        .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

    [Fact]
    public void Scoped_один_на_запрос()
    {
        using var provider = Build();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var context = first.ServiceProvider.GetRequiredService<IRequestContext>();
        Assert.Same(context, first.ServiceProvider.GetRequiredService<IRequestContext>());
        Assert.NotSame(context, second.ServiceProvider.GetRequiredService<IRequestContext>());
    }

    [Fact]
    public void Все_правила_и_transient_калькулятор()
    {
        using var provider = Build();
        using var scope = provider.CreateScope();

        var calculator = scope.ServiceProvider.GetRequiredService<PriceCalculator>();

        Assert.Equal(2, calculator.Rules);
        Assert.NotSame(calculator, scope.ServiceProvider.GetRequiredService<PriceCalculator>());
    }

    [Fact]
    public void Контейнер_закрывает_singleton()
    {
        var provider = Build();
        var log = provider.GetRequiredService<AuditLog>();

        provider.Dispose();

        Assert.True(log.Disposed);
    }

    [Fact]
    public void Кэш_берёт_новый_репозиторий()
    {
        using var provider = Build();
        var cache = provider.GetRequiredService<ReportCache>();

        Assert.NotEqual(cache.Load(), cache.Load());
    }
}
