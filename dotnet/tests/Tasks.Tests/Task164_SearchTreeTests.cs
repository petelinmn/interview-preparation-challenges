using Tasks.Task164_SearchTree;

namespace Tasks.Tests;

public class Task164_SearchTreeTests
{
    private static readonly Node Tree = new(8, new(3, new(1), new(6, new(4), new(7))), new(10));

    [Fact]
    public void IsValid()
    {
        Assert.True(SearchTree.IsValid(Tree));
        Assert.True(SearchTree.IsValid(new Node(int.MinValue, Right: new Node(int.MaxValue))));
        // 9 больше родителя 3, но стоит слева от корня 8.
        Assert.False(SearchTree.IsValid(new Node(8, new Node(3, Right: new Node(9)))));
        Assert.False(SearchTree.IsValid(new Node(2, new Node(2))));
    }

    [Fact]
    public void KthSmallest()
    {
        Assert.Equal(1, SearchTree.KthSmallest(Tree, 1));
        Assert.Equal(6, SearchTree.KthSmallest(Tree, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => SearchTree.KthSmallest(Tree, 8));
    }

    [Theory]
    [InlineData(4, 7, 6)]
    [InlineData(1, 7, 3)]
    [InlineData(4, 10, 8)]
    [InlineData(3, 4, 3)]
    public void CommonAncestor(int a, int b, int expected) =>
        Assert.Equal(expected, SearchTree.LowestCommonAncestor(Tree, a, b));
}
