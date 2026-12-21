using Tasks.Task87_MutableStruct;

namespace Tasks.Tests;

public class Task87_StructQuizTests
{
    [Fact]
    public void Predictions_MatchReality()
    {
        var actual = StructQuiz.Actual();
        var expected = StructQuiz.Expected();

        Assert.Equal(actual.Length, expected.Length);
        for (var i = 0; i < actual.Length; i++)
            Assert.True(actual[i] == expected[i], $"Сценарий {i + 1}: на самом деле {actual[i]}, ответ {expected[i]}");
    }
}
