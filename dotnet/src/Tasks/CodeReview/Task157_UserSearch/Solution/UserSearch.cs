namespace Tasks.CodeReview.Task157_UserSearch.Solution;

// Замечания к исходному коду:
//   1. SQL-инъекция через term и sortBy.
//   2. AND связывает сильнее OR: условие "... OR email LIKE" возвращает
//      пользователей чужих организаций и удалённых.
//   3. Имя колонки нельзя передать параметром: нужен белый список.
//   4. % и _ в term работают как шаблоны.
//   5. OFFSET = page * pageSize пропускает первую страницу.
//   6. Нет ограничения pageSize: можно выгрузить всю таблицу.
//   7. ORDER BY без уникального хвоста даёт нестабильные страницы.

public interface IDatabase
{
    IReadOnlyList<string> Query(string sql, IReadOnlyDictionary<string, object> parameters);
}

public sealed class UserSearch(IDatabase database)
{
    public const int MaxPageSize = 100;

    public IReadOnlyList<string> Search(int tenantId, string term, string sortBy, int page, int pageSize)
    {
        var column = sortBy switch
        {
            "name" => "name",
            "email" => "email",
            _ => throw new ArgumentException("Неизвестное поле сортировки", nameof(sortBy)),
        };
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(pageSize, MaxPageSize);

        var pattern = term.Replace(@"\", @"\\").Replace("%", @"\%").Replace("_", @"\_") + "%";

        var sql = "SELECT name FROM users " +
                  "WHERE tenant_id = @tenant AND deleted_at IS NULL " +
                  "AND (name LIKE @term OR email LIKE @term) " +
                  $"ORDER BY {column}, id " +
                  "LIMIT @limit OFFSET @offset";

        return database.Query(sql, new Dictionary<string, object>
        {
            ["@tenant"] = tenantId,
            ["@term"] = pattern,
            ["@limit"] = pageSize,
            ["@offset"] = checked((page - 1) * pageSize),
        });
    }
}
