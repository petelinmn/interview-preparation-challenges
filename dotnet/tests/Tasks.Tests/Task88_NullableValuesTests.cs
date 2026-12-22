using Tasks.Task88_NullableValues;

namespace Tasks.Tests;

public class Task88_NullableValuesTests
{
    [Fact]
    public void Sum_SkipsNulls()
    {
        Assert.Equal(6, NullableValues.Sum([1, null, 2, null, 3]));
        Assert.Equal(0, NullableValues.Sum([]));
        Assert.Equal(0, NullableValues.Sum([null, null]));
    }

    [Theory]
    [InlineData(null, 3, 3)]
    [InlineData(3, null, 3)]
    [InlineData(2, 5, 5)]
    [InlineData(-4, -9, -4)]
    public void Max_TreatsNullAsMissing(int? a, int? b, int? expected) =>
        Assert.Equal(expected, NullableValues.Max(a, b));

    [Fact]
    public void Max_BothNull_IsNull() => Assert.Null(NullableValues.Max(null, null));

    [Theory]
    [InlineData("42", 42)]
    [InlineData("-7", -7)]
    [InlineData(" 5 ", 5)]
    [InlineData("abc", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    [InlineData("1.5", null)]
    [InlineData("99999999999", null)]
    public void ParseOrNull(string? text, int? expected) => Assert.Equal(expected, NullableValues.ParseOrNull(text));

    [Fact]
    public void AllTrue_ThreeValuedLogic()
    {
        Assert.True(NullableValues.AllTrue([]));
        Assert.True(NullableValues.AllTrue([true, true]));
        Assert.False(NullableValues.AllTrue([true, false]));
        Assert.Null(NullableValues.AllTrue([true, null]));
        Assert.False(NullableValues.AllTrue([null, false]));
        Assert.False(NullableValues.AllTrue([false, null, true]));
    }

    [Fact]
    public void CompareNullsFirst()
    {
        Assert.Equal(0, NullableValues.CompareNullsFirst(null, null));
        Assert.True(NullableValues.CompareNullsFirst(null, int.MinValue) < 0);
        Assert.True(NullableValues.CompareNullsFirst(0, null) > 0);
        Assert.True(NullableValues.CompareNullsFirst(1, 2) < 0);
        Assert.Equal(0, NullableValues.CompareNullsFirst(5, 5));
    }

    [Fact]
    public void Quiz_PredictionsMatchReality()
    {
        var actual = LiftedQuiz.Actual();
        var expected = LiftedQuiz.Expected();

        Assert.Equal(actual.Length, expected.Length);
        for (var i = 0; i < actual.Length; i++)
            Assert.True(actual[i] == expected[i], $"Вопрос {i + 1}: на самом деле {actual[i]}, ответ {expected[i]}");
    }
}
