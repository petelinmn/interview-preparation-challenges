using Tasks.Task83_Polymorphism;

namespace Tasks.Tests;

public class Task83_PolymorphismQuizTests
{
    [Fact]
    public void Predictions_MatchReality()
    {
        var actual = Scenario.Actual();
        var expected = Scenario.Expected();

        Assert.Equal(actual.Length, expected.Length);
        for (var i = 0; i < actual.Length; i++)
            Assert.True(actual[i] == expected[i], $"Вопрос {i + 1}: на самом деле \"{actual[i]}\", ответ \"{expected[i]}\"");
    }
}
