using Tasks.Task61_UnionFind;

namespace Tasks.Tests;

public class Task61_UnionFindTests
{
    [Fact]
    public void InitiallyEveryoneIsAlone()
    {
        var uf = new UnionFind(5);

        Assert.Equal(5, uf.ComponentCount);
        Assert.False(uf.Connected(0, 1));
        Assert.True(uf.Connected(2, 2));
        Assert.Equal(1, uf.SizeOf(3));
        Assert.Equal(4, uf.Find(4));
    }

    [Fact]
    public void Union_MergesGroups()
    {
        var uf = new UnionFind(6);

        Assert.True(uf.Union(0, 1));
        Assert.True(uf.Union(2, 3));
        Assert.True(uf.Union(1, 3));

        Assert.Equal(3, uf.ComponentCount);
        Assert.True(uf.Connected(0, 2));
        Assert.True(uf.Connected(1, 3));
        Assert.False(uf.Connected(0, 4));
        Assert.Equal(4, uf.SizeOf(2));
        Assert.Equal(1, uf.SizeOf(5));
    }

    [Fact]
    public void Union_OfAlreadyConnected_ReturnsFalse()
    {
        var uf = new UnionFind(3);
        uf.Union(0, 1);
        uf.Union(1, 2);

        Assert.False(uf.Union(0, 2));
        Assert.False(uf.Union(1, 1));
        Assert.Equal(1, uf.ComponentCount);
    }

    [Fact]
    public void Find_ReturnsSameRepresentativeWithinGroup()
    {
        var uf = new UnionFind(8);
        foreach (var x in new[] { 1, 2, 3, 4 }) uf.Union(0, x);

        var root = uf.Find(0);

        Assert.All(new[] { 1, 2, 3, 4 }, x => Assert.Equal(root, uf.Find(x)));
        Assert.NotEqual(root, uf.Find(7));
    }

    [Fact]
    public void ZeroElements_IsAllowed() => Assert.Equal(0, new UnionFind(0).ComponentCount);

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new UnionFind(-1));

        var uf = new UnionFind(3);
        Assert.Throws<ArgumentOutOfRangeException>(() => uf.Find(3));
        Assert.Throws<ArgumentOutOfRangeException>(() => uf.Find(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => uf.Union(0, 5));
        Assert.Throws<ArgumentOutOfRangeException>(() => uf.Connected(-1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(() => uf.SizeOf(3));
    }

    [Fact]
    public void RandomUnions_MatchNaiveLabeling()
    {
        const int n = 200;
        var random = new Random(4);
        var uf = new UnionFind(n);
        var label = Enumerable.Range(0, n).ToArray();

        for (var step = 0; step < 300; step++)
        {
            var a = random.Next(n);
            var b = random.Next(n);
            var merged = label[a] != label[b];

            Assert.Equal(merged, uf.Union(a, b));

            if (merged)
            {
                var from = label[b];
                var to = label[a];
                for (var i = 0; i < n; i++)
                    if (label[i] == from) label[i] = to;
            }
        }

        Assert.Equal(label.Distinct().Count(), uf.ComponentCount);
        for (var i = 0; i < n; i++)
        {
            Assert.Equal(label.Count(l => l == label[i]), uf.SizeOf(i));
            for (var j = i; j < n; j += 7)
                Assert.Equal(label[i] == label[j], uf.Connected(i, j));
        }
    }

    [Fact(Timeout = 10_000)]
    public async Task LongChain_DoesNotOverflowStack_AndIsFast() => await Task.Run(() =>
    {
        const int n = 1_000_000;
        var uf = new UnionFind(n);

        for (var i = 0; i + 1 < n; i++) uf.Union(i, i + 1);

        Assert.Equal(1, uf.ComponentCount);
        Assert.True(uf.Connected(0, n - 1));
        Assert.Equal(n, uf.SizeOf(n / 2));
        Assert.Equal(uf.Find(0), uf.Find(n - 1));
    });

    [Fact(Timeout = 10_000)]
    public async Task ChainBuiltFromTheLeaf_StaysFast() => await Task.Run(() =>
    {
        // Без union by size/сжатия пути такая последовательность строит цепочку, и Find даёт O(n^2).
        const int n = 200_000;
        var uf = new UnionFind(n);

        for (var i = n - 1; i > 0; i--) uf.Union(i, i - 1);
        for (var i = 0; i < n; i++) uf.Find(i);

        Assert.Equal(1, uf.ComponentCount);
    });
}
