using System.Runtime.CompilerServices;
using Tasks.Task90_ModernSyntax;

namespace Tasks.Tests;

public class Task90_ModernSyntaxTests
{
    [Fact]
    public void Order_ExposesIdItemsAndCount()
    {
        var order = new Order(7, ["a", "b"]);

        Assert.Equal(7, order.Id);
        Assert.Equal(["a", "b"], order.Items);
        Assert.Equal(2, order.Count);
    }

    [Fact]
    public void Order_CopiesItems()
    {
        var source = new List<string> { "a" };
        var order = new Order(1, source);

        source.Add("b");

        Assert.Equal(["a"], order.Items);
        Assert.Equal(1, order.Count);
    }

    [Fact]
    public void Order_NullItems_Throws() =>
        Assert.Throws<ArgumentNullException>(() => new Order(1, null!));

    [Fact]
    public void UserProfile_NameIsRequired_AgeIsInitOnly()
    {
        var nameProperty = typeof(UserProfile).GetProperty(nameof(UserProfile.Name))!;
        var ageProperty = typeof(UserProfile).GetProperty(nameof(UserProfile.Age))!;

        Assert.True(nameProperty.IsDefined(typeof(RequiredMemberAttribute), inherit: false), "Name должно быть required");
        Assert.Contains(ageProperty.SetMethod!.ReturnParameter.GetRequiredCustomModifiers(), t => t == typeof(IsExternalInit));
        Assert.Contains(nameProperty.SetMethod!.ReturnParameter.GetRequiredCustomModifiers(), t => t == typeof(IsExternalInit));
    }

    [Fact]
    public void UserProfile_Rename_ReturnsNewCopy()
    {
        var original = new UserProfile { Name = "Ann", Age = 30 };

        var renamed = original.Rename("Bob");

        Assert.Equal("Ann", original.Name);
        Assert.Equal("Bob", renamed.Name);
        Assert.Equal(30, renamed.Age);
        Assert.NotSame(original, renamed);
    }

    [Fact]
    public void UserProfile_HasValueEquality()
    {
        Assert.Equal(new UserProfile { Name = "A", Age = 1 }, new UserProfile { Name = "A", Age = 1 });
        Assert.NotEqual(new UserProfile { Name = "A" }, new UserProfile { Name = "B" });
    }

    [Fact]
    public void Merge_ConcatenatesIntoNewArray()
    {
        int[] a = [1, 2];
        int[] b = [3];

        var merged = Spread.Merge(a, b);

        Assert.Equal([1, 2, 3], merged);
        Assert.Equal([1, 2], a);
        Assert.Empty(Spread.Merge([], []));
    }

    [Theory]
    [InlineData(new[] { 1, 2, 3, 4, 5 }, new[] { 2, 3, 4 })]
    [InlineData(new[] { 1, 2, 3 }, new[] { 2 })]
    [InlineData(new[] { 1, 2 }, new int[0])]
    [InlineData(new int[0], new int[0])]
    public void Middle_DropsFirstAndLast(int[] input, int[] expected) =>
        Assert.Equal(expected, Spread.Middle(input));

    [Theory]
    [InlineData(2, new[] { 4, 5 })]
    [InlineData(5, new[] { 1, 2, 3, 4, 5 })]
    [InlineData(9, new[] { 1, 2, 3, 4, 5 })]
    [InlineData(0, new int[0])]
    public void LastN_TakesFromTheEnd(int n, int[] expected) =>
        Assert.Equal(expected, Spread.LastN([1, 2, 3, 4, 5], n));

    [Fact]
    public void LastN_Negative_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => Spread.LastN([1], -1));
}
