namespace Tasks.CodeReview.Task157_UserSearch;

// ============================================================================
// Задача 157 (code review): поиск пользователей
// ============================================================================
//
// Эндпоинт админки. Все аргументы приходят из строки запроса.
//
// Что должен делать класс:
//   • Search ищет пользователей СВОЕЙ организации (tenant_id), не удалённых,
//     у которых имя или email начинаются с term.
//   • Значения передаются только параметрами: @tenant, @term, @limit, @offset.
//   • % и _ в term — обычные символы (экранируются обратной косой чертой).
//   • sortBy — только "name" или "email", иначе ArgumentException.
//   • page с 1, pageSize от 1 до MaxPageSize; иначе ArgumentOutOfRangeException.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task157_"
// ============================================================================

public interface IDatabase
{
    IReadOnlyList<string> Query(string sql, IReadOnlyDictionary<string, object> parameters);
}

public sealed class UserSearch(IDatabase database)
{
    public const int MaxPageSize = 100;

    public IReadOnlyList<string> Search(int tenantId, string term, string sortBy, int page, int pageSize)
    {
        var sql = "SELECT name FROM users " +
                  $"WHERE tenant_id = {tenantId} AND deleted_at IS NULL " +
                  $"AND name LIKE '{term}%' OR email LIKE '{term}%' " +
                  $"ORDER BY {sortBy} " +
                  $"LIMIT {pageSize} OFFSET {page * pageSize}";

        return database.Query(sql, new Dictionary<string, object>());
    }
}
