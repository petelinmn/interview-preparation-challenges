using Tasks.Task51_Anagrams;

namespace Tasks.Tests;

public class Task51_AnagramGroupsTests
{
    private static string[][] Run(params string[] words) =>
        AnagramGroups.Group(words).Select(g => g.ToArray()).ToArray();

    [Fact]
    public void GroupsAnagrams_InFirstSeenOrder()
    {
        var groups = Run("eat", "tea", "tan", "ate", "nat", "bat");

        Assert.Equal(3, groups.Length);
        Assert.Equal(["eat", "tea", "ate"], groups[0]);
        Assert.Equal(["tan", "nat"], groups[1]);
        Assert.Equal(["bat"], groups[2]);
    }

    [Fact]
    public void Empty_NoGroups() => Assert.Empty(Run());

    [Fact]
    public void CaseOfLettersMatters()
    {
        var groups = Run("Eat", "tea");

        Assert.Equal(2, groups.Length);
    }

    [Fact]
    public void Duplicates_AreKept()
    {
        var groups = Run("abc", "cab", "abc");

        Assert.Single(groups);
        Assert.Equal(["abc", "cab", "abc"], groups[0]);
    }

    [Fact]
    public void EmptyStrings_FormOneGroup()
    {
        var groups = Run("", "a", "");

        Assert.Equal(2, groups.Length);
        Assert.Equal(["", ""], groups[0]);
        Assert.Equal(["a"], groups[1]);
    }

    [Fact]
    public void DifferentLengths_AreNotAnagrams()
    {
        var groups = Run("ab", "abb");

        Assert.Equal(2, groups.Length);
    }

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => AnagramGroups.Group(null!));

    [Fact(Timeout = 10_000)]
    public async Task ManyWords_AreGroupedQuickly() => await Task.Run(() =>
    {
        var random = new Random(1);
        var words = Enumerable.Range(0, 100_000)
            .Select(_ => new string(Enumerable.Range(0, 6).Select(_ => (char)('a' + random.Next(3))).ToArray()))
            .ToList();

        var groups = AnagramGroups.Group(words);

        Assert.Equal(words.Count, groups.Sum(g => g.Count));
        Assert.All(groups, g => Assert.Single(g.Select(w => string.Concat(w.Order())).Distinct()));
    });
}
