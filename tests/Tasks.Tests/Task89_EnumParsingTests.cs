using Tasks.Task89_Enums;

namespace Tasks.Tests;

public class Task89_EnumParsingTests
{
    [Theory]
    [InlineData("Active", Status.Active)]
    [InlineData("active", Status.Active)]
    [InlineData("  BLOCKED ", Status.Blocked)]
    [InlineData("unknown", Status.Unknown)]
    public void ParseStatus_ParsesNamesIgnoringCaseAndSpaces(string text, Status expected) =>
        Assert.Equal(expected, EnumParsing.ParseStatus(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("deleted")]
    [InlineData("1")]
    [InlineData("2")]
    [InlineData("99")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("Active,Blocked")]
    [InlineData("Active, Blocked")]
    [InlineData("1,2")]
    public void ParseStatus_EverythingElse_IsUnknown(string? text) =>
        Assert.Equal(Status.Unknown, EnumParsing.ParseStatus(text));

    [Fact]
    public void IsValid_ChecksDefinedValues()
    {
        Assert.True(EnumParsing.IsValid(Status.Active));
        Assert.True(EnumParsing.IsValid(default));
        Assert.False(EnumParsing.IsValid((Status)42));
        Assert.False(EnumParsing.IsValid((Status)3));
    }

    [Theory]
    [InlineData(0, Status.Unknown)]
    [InlineData(1, Status.Active)]
    [InlineData(2, Status.Blocked)]
    public void FromInt_Defined(int value, Status expected) => Assert.Equal(expected, EnumParsing.FromInt(value));

    [Theory]
    [InlineData(3)]
    [InlineData(-1)]
    [InlineData(int.MaxValue)]
    public void FromInt_Undefined_Throws(int value) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => EnumParsing.FromInt(value));

    private enum Color
    {
        Blue = 3,
        Red = 1,
        Green = 2,
    }

    [Fact]
    public void Names_InOrderOfValues()
    {
        Assert.Equal(["Unknown", "Active", "Blocked"], EnumParsing.Names<Status>());
        Assert.Equal(["Red", "Green", "Blue"], EnumParsing.Names<Color>());
    }
}
