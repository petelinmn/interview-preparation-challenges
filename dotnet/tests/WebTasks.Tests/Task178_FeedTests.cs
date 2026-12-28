using WebTasks.Task178_EfPagination;

namespace WebTasks.Tests;

public class Task178_FeedTests
{
    private const int TimeoutMs = 10_000;

    private static TestDb<FeedContext> Seed()
    {
        var db = new TestDb<FeedContext>(o => new FeedContext(o));
        using var context = db.Create();
        context.Posts.AddRange(Enumerable.Range(1, 5).Select(i => new Post { Id = i, Title = $"p{i}" }));
        context.SaveChanges();
        db.Commands.Count = 0;
        return db;
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Страницы_не_сдвигаются_при_вставке()
    {
        using var db = Seed();
        await using var context = db.Create();
        var feed = new Feed(context);

        var first = await feed.PageAsync(null, 2);
        Assert.Equal([5, 4], first.Items.Select(p => p.Id));
        Assert.Empty(context.ChangeTracker.Entries());

        await using (var other = db.Create())
        {
            other.Posts.Add(new Post { Id = 6, Title = "новый" });
            await other.SaveChangesAsync();
        }

        var second = await feed.PageAsync(first.NextCursor, 2);
        var third = await feed.PageAsync(second.NextCursor, 2);
        Assert.Equal([3, 2], second.Items.Select(p => p.Id));
        Assert.Equal([1], third.Items.Select(p => p.Id));
        Assert.Null(third.NextCursor);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(0)]
    [InlineData(101)]
    public async Task Неверный_размер(int size)
    {
        using var db = Seed();
        await using var context = db.Create();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => new Feed(context).PageAsync(null, size));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Архивация_без_загрузки()
    {
        using var db = Seed();
        await using var context = db.Create();
        var feed = new Feed(context);

        Assert.Equal(2, await feed.ArchiveOlderThanAsync(3));
        Assert.Equal(1, await feed.ArchiveOlderThanAsync(4));
        Assert.Equal(0, db.Commands.Count);
        Assert.Equal([5, 4], (await feed.PageAsync(null, 10)).Items.Select(p => p.Id));
    }
}
