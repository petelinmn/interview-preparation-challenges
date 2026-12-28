using Tasks.Task163_TreeTraversal;

namespace Tasks.Tests;

public class Task163_TreeTraversalTests
{
    private static readonly Node Tree = new(4, new(2, new(1), new(3)), new(6, Right: new(7)));

    [Fact]
    public void InOrder() => Assert.Equal([1, 2, 3, 4, 6, 7], TreeTraversal.InOrder(Tree));

    [Fact]
    public void Levels()
    {
        var levels = TreeTraversal.Levels(Tree);

        Assert.Equal(3, levels.Count);
        Assert.Equal([2, 6], levels[1]);
        Assert.Equal([1, 3, 7], levels[2]);
    }

    [Fact]
    public void Пустое_и_вырожденное_дерево()
    {
        Node? chain = null;
        for (var i = 0; i < 100_000; i++) chain = new Node(i, Left: chain);

        Assert.Equal(0, TreeTraversal.Height(null));
        Assert.Equal(100_000, TreeTraversal.Height(chain));
        Assert.Equal(100_000, TreeTraversal.InOrder(chain).Count);
    }
}
