using Tasks.Task151_OrderedMap;

namespace Tasks.Tests;

public class Task151_OrderedMapTests
{
    private static OrderedMap Sample()
    {
        var m = new OrderedMap();
        m.Set("host", "localhost");
        m.Set("port", "5432");
        m.Set("user", "app");
        return m;
    }

    [Fact]
    public void Set_NewKeys_AppendInOrder() => Assert.Equal(["host", "port", "user"], Sample().Keys);

    [Fact]
    public void Set_ExistingKey_KeepsPosition()
    {
        var m = Sample();
        m.Set("port", "6543");

        Assert.Equal(["host", "port", "user"], m.Keys);
        Assert.Equal("6543", m.Get("port"));
    }

    [Fact]
    public void Get_Missing_Throws() =>
        Assert.Throws<KeyNotFoundException>(() => Sample().Get("nope"));

    [Fact]
    public void MoveToFront()
    {
        var m = Sample();
        m.MoveToFront("user");

        Assert.Equal(["user", "host", "port"], m.Keys);
        Assert.Equal("app", m.Get("user"));
        Assert.Throws<KeyNotFoundException>(() => m.MoveToFront("nope"));
    }

    [Fact]
    public void InsertAfter()
    {
        var m = Sample();
        m.InsertAfter("host", "scheme", "tcp");
        m.InsertAfter("user", "tail", "t");

        Assert.Equal(["host", "scheme", "port", "user", "tail"], m.Keys);
        Assert.Equal("tcp", m.Get("scheme"));
    }

    [Fact]
    public void InsertAfter_Errors()
    {
        var m = Sample();
        Assert.Throws<KeyNotFoundException>(() => m.InsertAfter("nope", "k", "v"));
        Assert.Throws<ArgumentException>(() => m.InsertAfter("host", "port", "v"));
        Assert.Equal(3, m.Keys.Count);
    }

    [Fact]
    public void Rename_KeepsPositionAndValue()
    {
        var m = Sample();
        m.Rename("port", "tcp_port");

        Assert.Equal(["host", "tcp_port", "user"], m.Keys);
        Assert.Equal("5432", m.Get("tcp_port"));
        Assert.Throws<KeyNotFoundException>(() => m.Get("port"));
    }

    [Fact]
    public void Rename_Errors_AndNoOp()
    {
        var m = Sample();
        Assert.Throws<KeyNotFoundException>(() => m.Rename("nope", "x"));
        Assert.Throws<ArgumentException>(() => m.Rename("host", "user"));
        m.Rename("host", "host");

        Assert.Equal(["host", "port", "user"], m.Keys);
        Assert.Equal("localhost", m.Get("host"));
    }

    [Fact]
    public void Remove()
    {
        var m = Sample();
        Assert.True(m.Remove("port"));
        Assert.False(m.Remove("port"));
        Assert.Equal(["host", "user"], m.Keys);
    }

    [Fact]
    public void Keys_AreCaseSensitive()
    {
        var m = new OrderedMap();
        m.Set("A", "1");
        m.Set("a", "2");
        Assert.Equal(["A", "a"], m.Keys);
    }
}
