using System.Security.Cryptography;
using System.Text;
using Tasks.Task63_ConsistentHash;

namespace Tasks.Tests;

public class Task63_ConsistentHashRingTests
{
    // Стабильный хеш: на разных машинах и запусках результат один.
    private static uint Sha(string s) => BitConverter.ToUInt32(SHA256.HashData(Encoding.UTF8.GetBytes(s)));

    private static ConsistentHashRing Ring(int virtualNodes, params string[] nodes)
    {
        var ring = new ConsistentHashRing(virtualNodes, Sha);
        foreach (var node in nodes) ring.AddNode(node);
        return ring;
    }

    private static List<string> Keys(int count) => Enumerable.Range(0, count).Select(i => $"key-{i}").ToList();

    [Fact]
    public void InvalidArguments_Throw()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ConsistentHashRing(0, Sha));
        Assert.Throws<ArgumentNullException>(() => new ConsistentHashRing(1, null!));
        Assert.Throws<ArgumentNullException>(() => Ring(1).AddNode(null!));
        Assert.Throws<ArgumentNullException>(() => Ring(1, "a").GetNode(null!));
    }

    [Fact]
    public void EmptyRing_Throws() => Assert.Throws<InvalidOperationException>(() => Ring(10).GetNode("x"));

    [Fact]
    public void ExactSemantics_FirstPointAtOrAfterHash_WithWrapAround()
    {
        var hashes = new Dictionary<string, uint>
        {
            ["A#0"] = 100, ["B#0"] = 200,
            ["k1"] = 150, ["k2"] = 250, ["k3"] = 50, ["k4"] = 100, ["k5"] = 200, ["k6"] = 101,
        };
        var ring = new ConsistentHashRing(1, key => hashes[key]);
        ring.AddNode("A");
        ring.AddNode("B");

        Assert.Equal("B", ring.GetNode("k1")); // 150 -> следующая точка 200
        Assert.Equal("A", ring.GetNode("k2")); // 250 -> за последней точкой, заворачиваем на 100
        Assert.Equal("A", ring.GetNode("k3")); //  50 -> ближайшая точка 100
        Assert.Equal("A", ring.GetNode("k4")); // 100 -> ровно на точке A
        Assert.Equal("B", ring.GetNode("k5")); // 200 -> ровно на точке B
        Assert.Equal("B", ring.GetNode("k6")); // 101 -> 200
    }

    [Fact]
    public void SingleNode_OwnsEverything()
    {
        var ring = Ring(50, "only");

        Assert.All(Keys(200), key => Assert.Equal("only", ring.GetNode(key)));
    }

    [Fact]
    public void ResultIsStable_AndIndependentOfAddOrder()
    {
        var first = Ring(100, "a", "b", "c");
        var second = Ring(100, "c", "a", "b");

        foreach (var key in Keys(2_000))
        {
            Assert.Equal(first.GetNode(key), first.GetNode(key));
            Assert.Equal(first.GetNode(key), second.GetNode(key));
        }
    }

    [Fact]
    public void Nodes_AreTracked()
    {
        var ring = Ring(5, "a", "b");

        Assert.Equal(["a", "b"], ring.Nodes.Order());
        Assert.True(ring.RemoveNode("a"));
        Assert.False(ring.RemoveNode("a"));
        Assert.False(ring.RemoveNode("never-existed"));
        Assert.Equal(["b"], ring.Nodes);
        Assert.Throws<ArgumentException>(() => ring.AddNode("b"));
    }

    [Fact]
    public void KeysAreSpreadAcrossNodes()
    {
        var ring = Ring(100, "a", "b", "c");

        var counts = Keys(10_000).GroupBy(ring.GetNode).ToDictionary(g => g.Key, g => g.Count());

        Assert.Equal(3, counts.Count);
        Assert.All(counts.Values, count => Assert.InRange(count, 2_000, 4_700));
    }

    [Fact]
    public void AddingNode_MovesKeysOnlyToTheNewNode()
    {
        var ring = Ring(100, "a", "b", "c");
        var keys = Keys(5_000);
        var before = keys.ToDictionary(k => k, ring.GetNode);

        ring.AddNode("d");
        var after = keys.ToDictionary(k => k, ring.GetNode);

        var moved = keys.Where(k => before[k] != after[k]).ToList();
        Assert.All(moved, key => Assert.Equal("d", after[key]));
        Assert.InRange(moved.Count, 500, 2_000); // ~1/4 ключей, а не почти все
    }

    [Fact]
    public void RemovingNode_MovesOnlyItsKeys()
    {
        var ring = Ring(100, "a", "b", "c", "d");
        var keys = Keys(5_000);
        var before = keys.ToDictionary(k => k, ring.GetNode);

        ring.RemoveNode("b");
        var after = keys.ToDictionary(k => k, ring.GetNode);

        foreach (var key in keys)
        {
            if (before[key] == "b") Assert.NotEqual("b", after[key]);
            else Assert.Equal(before[key], after[key]);
        }
    }

    [Fact]
    public void RemoveThenAdd_RestoresTheSameMapping()
    {
        var ring = Ring(50, "a", "b", "c");
        var keys = Keys(1_000);
        var before = keys.ToDictionary(k => k, ring.GetNode);

        ring.RemoveNode("c");
        ring.AddNode("c");

        Assert.All(keys, key => Assert.Equal(before[key], ring.GetNode(key)));
    }

    [Fact]
    public void RemovingTheLastNode_EmptiesTheRing()
    {
        var ring = Ring(5, "a");

        ring.RemoveNode("a");

        Assert.Throws<InvalidOperationException>(() => ring.GetNode("x"));
    }
}
