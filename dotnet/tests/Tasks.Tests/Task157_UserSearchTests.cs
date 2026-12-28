using Tasks.CodeReview.Task157_UserSearch;

namespace Tasks.Tests;

public class Task157_UserSearchTests
{
    private sealed class Database : IDatabase
    {
        public string Sql = "";
        public IReadOnlyDictionary<string, object> Parameters = new Dictionary<string, object>();

        public IReadOnlyList<string> Query(string sql, IReadOnlyDictionary<string, object> parameters)
        {
            (Sql, Parameters) = (sql, parameters);
            return [];
        }
    }

    private static Database Run(string term = "ann", string sortBy = "name", int page = 1, int pageSize = 10)
    {
        var database = new Database();
        new UserSearch(database).Search(7, term, sortBy, page, pageSize);
        return database;
    }

    [Fact]
    public void Значения_передаются_параметрами()
    {
        var database = Run(term: "x' OR '1'='1");

        Assert.DoesNotContain("'1'='1", database.Sql);
        Assert.Equal(7, database.Parameters["@tenant"]);
    }

    [Fact]
    public void OR_взят_в_скобки()
    {
        Assert.Matches(@"AND \(name LIKE @term OR email LIKE @term\)", Run().Sql);
    }

    [Fact]
    public void Символы_шаблона_экранируются()
    {
        Assert.Equal(@"50\%\_%", Run(term: "50%_").Parameters["@term"]);
    }

    [Fact]
    public void Сортировка_по_белому_списку()
    {
        Assert.Throws<ArgumentException>(() => Run(sortBy: "name; DROP TABLE users"));
    }

    [Fact]
    public void Первая_страница_без_смещения()
    {
        Assert.Equal(0, Run(page: 1).Parameters["@offset"]);
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 1000)]
    public void Неверная_пагинация(int page, int pageSize)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Run(page: page, pageSize: pageSize));
    }
}
