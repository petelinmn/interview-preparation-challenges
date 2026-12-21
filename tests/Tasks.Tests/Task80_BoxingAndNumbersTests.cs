using Tasks.Task80_Boxing;

namespace Tasks.Tests;

public class Task80_BoxingAndNumbersTests
{
    [Fact]
    public void SumBoxed_MixedNumericTypes()
    {
        object?[] values = [1, 2L, 3.5, 4.5f, (short)5, (byte)6, 7m, 8u];

        Assert.Equal(37.0, NumericSum.SumBoxed(values));
    }

    [Fact]
    public void SumBoxed_Empty_IsZero() => Assert.Equal(0.0, NumericSum.SumBoxed([]));

    [Fact]
    public void SumBoxed_RejectsNonNumbers()
    {
        var ex = Assert.Throws<ArgumentException>(() => NumericSum.SumBoxed([1, "5"]));
        Assert.Contains("String", ex.Message);

        Assert.Throws<ArgumentException>(() => NumericSum.SumBoxed([true]));
        Assert.Throws<ArgumentException>(() => NumericSum.SumBoxed(['a']));
        Assert.Throws<ArgumentException>(() => NumericSum.SumBoxed([null]));
    }

    [Fact]
    public void Sum_WorksForDifferentNumericTypes()
    {
        Assert.Equal(6, NumericSum.Sum([1, 2, 3]));
        Assert.Equal(6L, NumericSum.Sum([1L, 2L, 3L]));
        Assert.Equal(1.5, NumericSum.Sum([0.5, 1.0]));
        Assert.Equal(3.3m, NumericSum.Sum([1.1m, 2.2m]));
    }

    [Fact]
    public void Sum_Empty_IsZero()
    {
        Assert.Equal(0, NumericSum.Sum(Array.Empty<int>()));
        Assert.Equal(0.0, NumericSum.Sum(Array.Empty<double>()));
    }

    [Fact]
    public void Quiz_PredictionsMatchReality()
    {
        var actual = BoxingQuiz.Actual();
        var expected = BoxingQuiz.Expected();

        Assert.Equal(7, expected.Length);
        for (var i = 0; i < actual.Length; i++)
            Assert.True(actual[i] == expected[i], $"Вопрос {i + 1}: ожидалось {actual[i]}, ответ {expected[i]}");
    }
}
