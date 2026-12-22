using Tasks.Task34_NullHandling;

namespace Tasks.Tests;

public class Task34_NullSafeTests
{
    [Fact]
    public void DisplayName()
    {
        Assert.Equal("Ada", NullSafe.DisplayName(new User("Ada", null)));
        Assert.Equal("Anonymous", NullSafe.DisplayName(null));
        Assert.Equal("Anonymous", NullSafe.DisplayName(new User(null, null)));
        Assert.Equal("Anonymous", NullSafe.DisplayName(new User("", null)));
        Assert.Equal("Anonymous", NullSafe.DisplayName(new User("   ", null)));
    }

    [Fact]
    public void CityOrUnknown()
    {
        Assert.Equal("Paris", NullSafe.CityOrUnknown(new User("A", new Address("Paris"))));
        Assert.Equal("unknown", NullSafe.CityOrUnknown(null));
        Assert.Equal("unknown", NullSafe.CityOrUnknown(new User("A", null)));
        Assert.Equal("unknown", NullSafe.CityOrUnknown(new User("A", new Address(null))));
    }

    [Fact]
    public void FirstNonEmpty()
    {
        Assert.Equal("b", NullSafe.FirstNonEmpty(null, "", "  ", "b", "c"));
        Assert.Equal("", NullSafe.FirstNonEmpty(null, " "));
        Assert.Equal("", NullSafe.FirstNonEmpty());
    }

    [Fact]
    public void GetOrCreateList_CreatesMissing_AndReusesExisting()
    {
        var map = new Dictionary<string, List<string>?>();

        var first = NullSafe.GetOrCreateList(map, "k");
        first.Add("x");
        var second = NullSafe.GetOrCreateList(map, "k");

        Assert.Same(first, second);
        Assert.Equal(["x"], map["k"]);
    }

    [Fact]
    public void GetOrCreateList_ReplacesNullValue()
    {
        var map = new Dictionary<string, List<string>?> { ["k"] = null };

        var list = NullSafe.GetOrCreateList(map, "k");

        Assert.Empty(list);
        Assert.Same(list, map["k"]);
    }
}
