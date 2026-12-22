using Tasks.Task57_TopoSort;

namespace Tasks.Tests;

public class Task57_DependencyResolverTests
{
    private static Dictionary<string, string[]> Deps(params (string Name, string[] On)[] items) =>
        items.ToDictionary(i => i.Name, i => i.On);

    [Fact]
    public void Empty_ReturnsEmpty() => Assert.Empty(DependencyResolver.Resolve(Deps()));

    [Fact]
    public void Null_Throws() => Assert.Throws<ArgumentNullException>(() => DependencyResolver.Resolve(null!));

    [Fact]
    public void Chain()
    {
        var order = DependencyResolver.Resolve(Deps(("c", ["b"]), ("b", ["a"]), ("a", [])));

        Assert.Equal(["a", "b", "c"], order);
    }

    [Fact]
    public void Diamond_IsLexicographicallySmallest()
    {
        var order = DependencyResolver.Resolve(Deps(
            ("app", ["lib", "log"]),
            ("lib", ["core"]),
            ("log", ["core"])));

        Assert.Equal(["core", "lib", "log", "app"], order);
    }

    [Fact]
    public void IndependentPackages_AreSortedByName()
    {
        var order = DependencyResolver.Resolve(Deps(("zeta", []), ("alpha", []), ("mid", [])));

        Assert.Equal(["alpha", "mid", "zeta"], order);
    }

    [Fact]
    public void PackagesOnlyMentionedAsDependencies_AreIncluded()
    {
        var order = DependencyResolver.Resolve(Deps(("app", ["ext"])));

        Assert.Equal(["ext", "app"], order);
    }

    [Fact]
    public void ChoosesSmallestAmongAvailable_NotJustSmallestOverall()
    {
        // "a" зависит от "z", поэтому не может идти первым, хотя имя меньше
        var order = DependencyResolver.Resolve(Deps(("a", ["z"]), ("b", [])));

        Assert.Equal(["b", "z", "a"], order);
    }

    [Fact]
    public void DuplicateDependencies_AreHarmless()
    {
        var order = DependencyResolver.Resolve(Deps(("b", ["a", "a", "a"]), ("a", [])));

        Assert.Equal(["a", "b"], order);
    }

    [Fact]
    public void EveryPackage_IsAfterItsDependencies()
    {
        var random = new Random(2);
        var map = new Dictionary<string, string[]>();
        for (var i = 0; i < 200; i++)
            map[$"p{i:D3}"] = Enumerable.Range(0, i).Where(_ => random.Next(10) == 0).Select(j => $"p{j:D3}").ToArray();

        var order = DependencyResolver.Resolve(map);

        Assert.Equal(map.Count, order.Count);
        var position = order.Select((name, index) => (name, index)).ToDictionary(x => x.name, x => x.index);
        foreach (var (name, on) in map)
            Assert.All(on, dependency => Assert.True(position[dependency] < position[name]));
    }

    [Fact]
    public void Cycle_Throws()
    {
        Assert.Throws<InvalidOperationException>(() =>
            DependencyResolver.Resolve(Deps(("a", ["b"]), ("b", ["c"]), ("c", ["a"]))));
        Assert.Throws<InvalidOperationException>(() =>
            DependencyResolver.Resolve(Deps(("a", ["a"]))));
        Assert.Throws<InvalidOperationException>(() =>
            DependencyResolver.Resolve(Deps(("ok", []), ("x", ["y"]), ("y", ["x"]))));
    }

    [Fact(Timeout = 10_000)]
    public async Task LongChain_IsFast() => await Task.Run(() =>
    {
        const int n = 100_000;
        var map = new Dictionary<string, string[]>();
        for (var i = 1; i < n; i++) map[$"p{i}"] = [$"p{i - 1}"];

        var order = DependencyResolver.Resolve(map);

        Assert.Equal(n, order.Count);
        Assert.Equal("p0", order[0]);
        Assert.Equal($"p{n - 1}", order[^1]);
    });
}
