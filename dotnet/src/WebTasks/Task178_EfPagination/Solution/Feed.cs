namespace WebTasks.Task178_EfPagination.Solution;

// OFFSET читает и выбрасывает все пропущенные строки и «плывёт» при вставках.
// Keyset (WHERE Id < @cursor) идёт по индексу. Берём size + 1 строку, чтобы
// узнать, есть ли следующая страница, без COUNT.
// ExecuteUpdate идёт мимо ChangeTracker: уже загруженные объекты устареют.

public sealed class Post
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public bool Archived { get; set; }
}

public sealed class FeedContext(DbContextOptions<FeedContext> options) : DbContext(options)
{
    public DbSet<Post> Posts => Set<Post>();
}

public sealed record Page(IReadOnlyList<Post> Items, int? NextCursor);

public sealed class Feed(FeedContext context)
{
    public async Task<Page> PageAsync(int? afterId, int size)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(size, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(size, 100);

        var items = await context.Posts
            .AsNoTracking()
            .Where(p => !p.Archived && (afterId == null || p.Id < afterId))
            .OrderByDescending(p => p.Id)
            .Take(size + 1)
            .ToListAsync();

        if (items.Count <= size)
            return new Page(items, null);

        items.RemoveAt(size);
        return new Page(items, items[^1].Id);
    }

    public Task<int> ArchiveOlderThanAsync(int id) =>
        context.Posts
            .Where(p => p.Id < id && !p.Archived)
            .ExecuteUpdateAsync(set => set.SetProperty(p => p.Archived, true));
}
