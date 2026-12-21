using Tasks.Task94_RecordTraps;

namespace Tasks.Tests;

public class Task94_CartTests
{
    [Fact]
    public void SameContent_IsEqual_WithSameHash()
    {
        var a = new Cart("1", new List<string> { "x", "y" });
        var b = new Cart("1", new[] { "x", "y" });

        Assert.Equal(a, b);
        Assert.True(a == b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Fact]
    public void DifferentContentOrIdOrOrder_IsNotEqual()
    {
        var cart = new Cart("1", ["x", "y"]);

        Assert.NotEqual(cart, new Cart("2", ["x", "y"]));
        Assert.NotEqual(cart, new Cart("1", ["y", "x"]));
        Assert.NotEqual(cart, new Cart("1", ["x"]));
    }

    [Fact]
    public void WorksAsDictionaryKey()
    {
        var dict = new Dictionary<Cart, string> { [new Cart("1", ["a"])] = "found" };

        Assert.Equal("found", dict[new Cart("1", ["a"])]);
    }

    [Fact]
    public void CopiesItemsOnCreation()
    {
        var source = new List<string> { "a" };
        var cart = new Cart("1", source);

        source.Add("b");
        source[0] = "changed";

        Assert.Equal(["a"], cart.Items);
    }

    [Fact]
    public void ItemsCannotBeModifiedThroughCast()
    {
        var cart = new Cart("1", ["a"]);

        Assert.False(cart.Items is List<string>);
        var asList = Assert.IsAssignableFrom<IList<string>>(cart.Items);
        Assert.True(asList.IsReadOnly);
        Assert.Throws<NotSupportedException>(() => asList.Add("hack"));
    }

    [Fact]
    public void NullItems_Throws() => Assert.Throws<ArgumentNullException>(() => new Cart("1", null!));

    [Fact]
    public void WithItem_ReturnsNewCart_OriginalUnchanged()
    {
        var original = new Cart("1", ["a"]);

        var extended = original.WithItem("b");

        Assert.Equal(["a"], original.Items);
        Assert.Equal(["a", "b"], extended.Items);
        Assert.Equal("1", extended.Id);
        Assert.NotEqual(original, extended);
    }

    [Fact]
    public void WithExpression_KeepsEquality()
    {
        var cart = new Cart("1", ["a", "b"]);

        var copy = cart with { };
        var renamed = cart with { Id = "2" };

        Assert.Equal(cart, copy);
        Assert.Equal(["a", "b"], renamed.Items);
        Assert.NotEqual(cart, renamed);
    }
}
