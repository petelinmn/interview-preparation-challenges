using System.Data.Common;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace WebTasks.Tests;

/// <summary>Приложение в памяти: без портов и сети.</summary>
internal static class TestApp
{
    public static async Task<WebApplication> StartAsync(
        Action<WebApplication> configure, Action<IServiceCollection>? services = null)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddRouting();
        services?.Invoke(builder.Services);

        var app = builder.Build();
        configure(app);
        await app.StartAsync();
        return app;
    }
}

/// <summary>SQLite в памяти: база живёт, пока открыто соединение.</summary>
internal sealed class TestDb<TContext> : IDisposable where TContext : DbContext
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly Func<DbContextOptions<TContext>, TContext> _create;

    public CommandCounter Commands { get; } = new();

    public TestDb(Func<DbContextOptions<TContext>, TContext> create)
    {
        _create = create;
        _connection.Open();
        using var context = Create();
        context.Database.EnsureCreated();
    }

    public TContext Create() => _create(
        new DbContextOptionsBuilder<TContext>().UseSqlite(_connection).AddInterceptors(Commands).Options);

    public void Dispose() => _connection.Dispose();
}

internal sealed class CommandCounter : DbCommandInterceptor
{
    public int Count;

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Count++;
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Count++;
        return ValueTask.FromResult(result);
    }
}
