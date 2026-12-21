using Tasks.Task45_FlagsEnum;

namespace Tasks.Tests;

public class Task45_PermissionHelperTests
{
    [Fact]
    public void Grant_AddsPermissions()
    {
        var p = PermissionHelper.Grant(Permissions.Read, Permissions.Write);

        Assert.Equal(Permissions.Read | Permissions.Write, p);
        Assert.Equal(p, PermissionHelper.Grant(p, Permissions.Read));
    }

    [Fact]
    public void Revoke_RemovesOnlyRequested()
    {
        Assert.Equal(Permissions.Read | Permissions.Delete,
            PermissionHelper.Revoke(Permissions.Admin, Permissions.Write));
        Assert.Equal(Permissions.Read, PermissionHelper.Revoke(Permissions.Read, Permissions.Write));
        Assert.Equal(Permissions.None, PermissionHelper.Revoke(Permissions.Admin, Permissions.Admin));
    }

    [Fact]
    public void Has_RequiresAllBits()
    {
        var rw = Permissions.Read | Permissions.Write;

        Assert.True(PermissionHelper.Has(rw, Permissions.Read));
        Assert.True(PermissionHelper.Has(rw, rw));
        Assert.False(PermissionHelper.Has(rw, Permissions.Admin));
        Assert.False(PermissionHelper.Has(Permissions.None, Permissions.Read));
        Assert.True(PermissionHelper.Has(Permissions.None, Permissions.None));
        Assert.True(PermissionHelper.Has(Permissions.Read, Permissions.None));
    }

    [Fact]
    public void HasAny_RequiresOneBit()
    {
        Assert.True(PermissionHelper.HasAny(Permissions.Read, Permissions.Admin));
        Assert.False(PermissionHelper.HasAny(Permissions.Read, Permissions.Write | Permissions.Delete));
        Assert.False(PermissionHelper.HasAny(Permissions.Admin, Permissions.None));
    }

    [Theory]
    [InlineData(Permissions.None, "None")]
    [InlineData(Permissions.Read, "Read")]
    [InlineData(Permissions.Delete | Permissions.Read, "Read | Delete")]
    [InlineData(Permissions.Admin, "Read | Write | Delete")]
    public void Describe(Permissions permissions, string expected) =>
        Assert.Equal(expected, PermissionHelper.Describe(permissions));

    [Theory]
    [InlineData("read", Permissions.Read)]
    [InlineData("Read, WRITE", Permissions.Read | Permissions.Write)]
    [InlineData("admin", Permissions.Admin)]
    [InlineData("none", Permissions.None)]
    public void Parse(string text, Permissions expected) =>
        Assert.Equal(expected, PermissionHelper.Parse(text));

    [Theory]
    [InlineData("execute")]
    [InlineData("read, fly")]
    [InlineData("")]
    public void Parse_Unknown_Throws(string text) =>
        Assert.Throws<ArgumentException>(() => PermissionHelper.Parse(text));
}
