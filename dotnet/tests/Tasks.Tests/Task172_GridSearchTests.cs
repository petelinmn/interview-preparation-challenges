using Tasks.Task172_GridBacktracking;

namespace Tasks.Tests;

public class Task172_GridSearchTests
{
    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 0)]
    [InlineData(4, 2)]
    [InlineData(8, 92)]
    public void Queens(int n, int expected) => Assert.Equal(expected, GridSearch.QueensCount(n));

    [Theory]
    [InlineData("ABCCED", true)]
    [InlineData("SEE", true)]
    [InlineData("ABCB", false)]
    [InlineData("", true)]
    public void Contains(string word, bool expected)
    {
        char[][] board = [['A', 'B', 'C', 'E'], ['S', 'F', 'C', 'S'], ['A', 'D', 'E', 'E']];

        Assert.Equal(expected, GridSearch.Contains(board, word));
        Assert.Equal("ABCE", new string(board[0]));
    }
}
