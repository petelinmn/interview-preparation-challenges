using Tasks.Task82_InitOrder;

namespace Tasks.Tests;

public class Task82_InitOrderQuizTests
{
    [Fact]
    public void ConstructionTrace_MatchesPrediction()
    {
        var actual = InitTrace.Capture(() => new QuizDerived());

        Assert.Equal(actual, Quiz.ExpectedConstructionTrace());
    }

    [Fact]
    public void StaticValues_MatchPrediction()
    {
        var actual = (StaticOrderQuiz.A, StaticOrderQuiz.B, StaticOrderQuiz.C);

        Assert.Equal(actual, Quiz.ExpectedStaticValues());
    }
}
