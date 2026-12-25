using Tasks.Task152_CollectionsQuiz;

namespace Tasks.Tests;

public class Task152_CollectionsQuizTests
{
    [Fact]
    public void Predictions_MatchRealBehavior() => Assert.Equal(CollectionsQuiz.Actual(), CollectionsQuiz.Expected());

    [Fact]
    public void Expected_HasEightAnswers() => Assert.Equal(8, CollectionsQuiz.Expected().Length);
}
