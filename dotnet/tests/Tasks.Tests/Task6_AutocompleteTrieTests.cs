using Tasks.Task6_Trie;

namespace Tasks.Tests;

public class Task6_AutocompleteTrieTests
{
    private static AutocompleteTrie Create(params string[] words)
    {
        var trie = new AutocompleteTrie();
        foreach (var word in words)
            trie.Add(word);
        return trie;
    }

    // ------------------------------------------------------------- аргументы

    [Fact]
    public void NullArguments_Throw()
    {
        var trie = Create("a");

        Assert.Throws<ArgumentNullException>(() => trie.Add(null!));
        Assert.Throws<ArgumentNullException>(() => trie.Contains(null!));
        Assert.Throws<ArgumentNullException>(() => trie.Remove(null!));
        Assert.Throws<ArgumentNullException>(() => trie.GetByPrefix(null!));
    }

    [Fact]
    public void EmptyWord_Throws()
    {
        var trie = Create("a");

        // ArgumentNullException — наследник ArgumentException, поэтому ThrowsAny
        Assert.ThrowsAny<ArgumentException>(() => trie.Add(""));
        Assert.ThrowsAny<ArgumentException>(() => trie.Contains(""));
        Assert.ThrowsAny<ArgumentException>(() => trie.Remove(""));
        Assert.Equal(1, trie.Count);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidLimit_Throws(int limit)
    {
        var trie = Create("a");

        Assert.Throws<ArgumentOutOfRangeException>(() => trie.GetByPrefix("a", limit));
    }

    // ------------------------------------------------------- Add / Contains

    [Fact]
    public void NewTrie_IsEmpty()
    {
        var trie = new AutocompleteTrie();

        Assert.Equal(0, trie.Count);
        Assert.False(trie.Contains("a"));
        Assert.Empty(trie.GetByPrefix(""));
    }

    [Fact]
    public void Add_ThenContains()
    {
        var trie = new AutocompleteTrie();

        Assert.True(trie.Add("apple"));

        Assert.True(trie.Contains("apple"));
        Assert.Equal(1, trie.Count);
    }

    [Fact]
    public void Add_Duplicate_ReturnsFalse_AndDoesNotChangeCount()
    {
        var trie = Create("apple");

        Assert.False(trie.Add("apple"));
        Assert.Equal(1, trie.Count);
    }

    [Fact]
    public void Prefix_IsNotAWord()
    {
        var trie = Create("apple");

        Assert.False(trie.Contains("app"));
        Assert.False(trie.Contains("a"));
        Assert.False(trie.Contains("apples"));
    }

    [Fact]
    public void Word_ThatIsPrefixOfAnother_CanBeAddedLater()
    {
        var trie = Create("apple");

        Assert.True(trie.Add("app"));   // путь уже есть, но слова "app" не было

        Assert.True(trie.Contains("app"));
        Assert.True(trie.Contains("apple"));
        Assert.Equal(2, trie.Count);
    }

    [Fact]
    public void IsCaseSensitive()
    {
        var trie = Create("Apple");

        Assert.False(trie.Contains("apple"));
        Assert.True(trie.Add("apple"));
        Assert.Equal(2, trie.Count);
    }

    [Fact]
    public void SupportsNonLatinCharacters()
    {
        var trie = Create("ёжик", "ель", "яблоко", "c#", "c++");

        Assert.True(trie.Contains("ёжик"));
        Assert.Equal(["c#", "c++"], trie.GetByPrefix("c"));
        Assert.Equal(["ель"], trie.GetByPrefix("е"));
    }

    // --------------------------------------------------------------- Remove

    [Fact]
    public void Remove_ExistingWord()
    {
        var trie = Create("apple", "banana");

        Assert.True(trie.Remove("apple"));

        Assert.False(trie.Contains("apple"));
        Assert.True(trie.Contains("banana"));
        Assert.Equal(1, trie.Count);
    }

    [Fact]
    public void Remove_Missing_ReturnsFalse()
    {
        var trie = Create("apple");

        Assert.False(trie.Remove("banana"));
        Assert.False(trie.Remove("app"));     // путь есть, слова нет
        Assert.False(trie.Remove("apples"));  // длиннее существующего
        Assert.Equal(1, trie.Count);
        Assert.True(trie.Contains("apple"));
    }

    [Fact]
    public void Remove_Twice_SecondReturnsFalse()
    {
        var trie = Create("apple");

        Assert.True(trie.Remove("apple"));
        Assert.False(trie.Remove("apple"));
        Assert.Equal(0, trie.Count);
    }

    [Fact]
    public void Remove_LongerWord_KeepsShorterPrefixWord()
    {
        var trie = Create("app", "apple");

        Assert.True(trie.Remove("apple"));

        Assert.True(trie.Contains("app"));
        Assert.Equal(["app"], trie.GetByPrefix("app"));
    }

    [Fact]
    public void Remove_ShorterWord_KeepsLongerWord()
    {
        var trie = Create("app", "apple");

        Assert.True(trie.Remove("app"));

        Assert.False(trie.Contains("app"));
        Assert.True(trie.Contains("apple"));
        Assert.Equal(["apple"], trie.GetByPrefix("app"));
    }

    [Fact]
    public void Remove_DoesNotBreakSiblingBranches()
    {
        var trie = Create("apple", "apply", "apt");

        Assert.True(trie.Remove("apple"));

        Assert.Equal(["apply", "apt"], trie.GetByPrefix("ap"));
    }

    [Fact]
    public void AfterRemovingEverything_TrieIsReusable()
    {
        var trie = Create("a", "ab", "abc");
        trie.Remove("abc");
        trie.Remove("a");
        trie.Remove("ab");

        Assert.Equal(0, trie.Count);
        Assert.Empty(trie.GetByPrefix(""));
        Assert.Empty(trie.GetByPrefix("a"));

        Assert.True(trie.Add("abc"));
        Assert.Equal(["abc"], trie.GetByPrefix("a"));
    }

    // ---------------------------------------------------------- GetByPrefix

    [Fact]
    public void GetByPrefix_ReturnsSortedMatches()
    {
        var trie = Create("banana", "apply", "app", "apple", "apricot", "bandana");

        Assert.Equal(["app", "apple", "apply", "apricot"], trie.GetByPrefix("ap"));
        Assert.Equal(["banana", "bandana"], trie.GetByPrefix("ban"));
    }

    [Fact]
    public void GetByPrefix_IncludesPrefixItself_WhenItIsAWord()
    {
        var trie = Create("app", "apple");

        Assert.Equal(["app", "apple"], trie.GetByPrefix("app"));
    }

    [Fact]
    public void GetByPrefix_ExactWordWithoutContinuations()
    {
        var trie = Create("apple", "banana");

        Assert.Equal(["apple"], trie.GetByPrefix("apple"));
    }

    [Fact]
    public void GetByPrefix_NoMatches_ReturnsEmpty()
    {
        var trie = Create("apple");

        Assert.Empty(trie.GetByPrefix("b"));
        Assert.Empty(trie.GetByPrefix("apples"));
    }

    [Fact]
    public void GetByPrefix_EmptyPrefix_ReturnsAllWords()
    {
        var trie = Create("c", "a", "b");

        Assert.Equal(["a", "b", "c"], trie.GetByPrefix("", limit: 100));
    }

    [Fact]
    public void GetByPrefix_RespectsLimit_AndReturnsFirstInOrder()
    {
        var trie = Create("a5", "a3", "a1", "a4", "a2");

        Assert.Equal(["a1", "a2"], trie.GetByPrefix("a", limit: 2));
        Assert.Equal(["a1", "a2", "a3", "a4", "a5"], trie.GetByPrefix("a", limit: 100));
    }

    [Fact]
    public void GetByPrefix_DefaultLimitIs10()
    {
        var trie = new AutocompleteTrie();
        for (var i = 0; i < 50; i++)
            trie.Add($"item{i:D2}");

        var result = trie.GetByPrefix("item");

        Assert.Equal(10, result.Count);
        Assert.Equal("item00", result[0]);
        Assert.Equal("item09", result[^1]);
    }

    [Fact]
    public void GetByPrefix_UsesOrdinalOrder()
    {
        // Ordinal: заглавные (A=65) раньше строчных (a=97); культурная сортировка дала бы другой порядок
        var trie = Create("b", "B", "a", "A");

        Assert.Equal(["A", "B", "a", "b"], trie.GetByPrefix(""));
    }

    // --------------------------------------------- сверка с эталонной моделью

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RandomOperations_MatchSortedSetModel(int seed)
    {
        var trie = new AutocompleteTrie();
        var model = new SortedSet<string>(StringComparer.Ordinal);
        var rnd = new Random(seed);

        string RandomWord(int maxLength) =>
            new(Enumerable.Range(0, rnd.Next(1, maxLength + 1)).Select(_ => (char)('a' + rnd.Next(3))).ToArray());

        for (var i = 0; i < 5_000; i++)
        {
            var word = RandomWord(5);
            switch (rnd.Next(4))
            {
                case 0:
                case 1:
                    Assert.Equal(model.Add(word), trie.Add(word));
                    break;
                case 2:
                    Assert.Equal(model.Remove(word), trie.Remove(word));
                    break;
                default:
                    Assert.Equal(model.Contains(word), trie.Contains(word));
                    var prefix = rnd.Next(4) == 0 ? "" : RandomWord(3);
                    var limit = rnd.Next(1, 20);
                    var expected = model.Where(w => w.StartsWith(prefix, StringComparison.Ordinal)).Take(limit);
                    Assert.Equal(expected, trie.GetByPrefix(prefix, limit));
                    break;
            }

            Assert.Equal(model.Count, trie.Count);
        }
    }

    // ------------------------------------------------------- производительность

    [Fact(Timeout = 5_000)]
    public async Task LargeDictionary_PrefixQueries_AreFast()
    {
        // 300 000 слов и 100 000 запросов. Если GetByPrefix перебирает весь
        // словарь или собирает всё поддерево перед тем как взять limit — не уложится.
        var trie = new AutocompleteTrie();

        await Task.Run(() =>
        {
            for (var i = 0; i < 300_000; i++)
                trie.Add($"w{i}");

            for (var i = 0; i < 100_000; i++)
            {
                var result = trie.GetByPrefix("w1", limit: 10);
                Assert.Equal(10, result.Count);
            }
        });

        Assert.Equal(300_000, trie.Count);
    }
}
