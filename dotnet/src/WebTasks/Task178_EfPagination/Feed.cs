namespace WebTasks.Task178_EfPagination;

// ============================================================================
// Задача 178: EF Core: keyset-пагинация и массовые операции
// ============================================================================
//
//   • PageAsync(afterId, size) — следующие size записей новее-к-старее (по Id
//     убыванию) после курсора afterId (null — первая страница). Возвращает
//     записи и курсор следующей страницы (null, если дальше пусто).
//     Без Skip: появление новых записей не должно сдвигать страницы.
//     size вне 1..100 -> ArgumentOutOfRangeException. Без отслеживания.
//   • ArchiveOlderThanAsync(id) — помечает Archived все записи с Id < id
//     одним UPDATE, не загружая их; возвращает число изменённых строк.
//     Уже архивные не считаются. Архивные записи не попадают в PageAsync.
//
// Проверка:  dotnet test tests/WebTasks.Tests --filter "FullyQualifiedName~Task178_"
// ============================================================================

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
    public Task<Page> PageAsync(int? afterId, int size) => throw new NotImplementedException();

    public Task<int> ArchiveOlderThanAsync(int id) => throw new NotImplementedException();
}
