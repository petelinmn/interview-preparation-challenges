using Tasks.CodeReview.Task160_SessionStore;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task160_SessionStoreTests
{
    private static readonly User Ann = new("acme", "ann");

    [Fact]
    public void Токен_непредсказуем()
    {
        var first = new SessionStore(new ManualTimeProvider()).Create(Ann);
        var second = new SessionStore(new ManualTimeProvider()).Create(Ann);

        Assert.NotEqual(first, second);
        Assert.True(first.Length >= 32);
    }

    [Fact]
    public void Сессия_истекает_по_TimeProvider()
    {
        var time = new ManualTimeProvider();
        var store = new SessionStore(time);
        var token = store.Create(Ann);

        time.Advance(SessionStore.Lifetime);

        Assert.Null(store.GetUser(token));
    }

    [Fact]
    public void Cleanup_удаляет_просроченные()
    {
        var time = new ManualTimeProvider();
        var store = new SessionStore(time);
        store.Create(Ann);
        time.Advance(SessionStore.Lifetime * 2);

        store.Cleanup();

        Assert.Equal(0, store.Count);
    }

    [Fact]
    public void Пользователи_не_склеиваются()
    {
        var store = new SessionStore(new ManualTimeProvider());
        store.Create(new User("ab", "c"));

        Assert.False(store.Has("a", "bc"));
    }

    [Fact]
    public void Has_не_видит_просроченные()
    {
        var time = new ManualTimeProvider();
        var store = new SessionStore(time);
        store.Create(Ann);

        time.Advance(SessionStore.Lifetime * 2);

        Assert.False(store.Has("acme", "ann"));
    }
}
