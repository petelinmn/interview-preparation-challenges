using Tasks.Task171_Backtracking;

namespace Tasks.Tests;

public class Task171_CombinatoricsTests
{
    private static string[] Sorted(IReadOnlyList<int[]> sets) =>
        sets.Select(s => string.Join(',', s)).Order(StringComparer.Ordinal).ToArray();

    [Fact]
    public void Subsets() =>
        Assert.Equal(["", "1", "1,2", "1,2,3", "1,3", "2", "2,3", "3"], Sorted(Combinatorics.Subsets([1, 2, 3])));

    [Fact]
    public void Permutations_без_повторов() =>
        Assert.Equal(["1,1,2", "1,2,1", "2,1,1"], Sorted(Combinatorics.Permutations([1, 2, 1])));

    [Fact]
    public void CombinationSum() =>
        Assert.Equal(["2,2,3", "7"], Sorted(Combinatorics.CombinationSum([2, 3, 6, 7], 7)));

    [Fact]
    public void Parentheses()
    {
        Assert.Equal(["((()))", "(()())", "(())()", "()(())", "()()()"],
            Combinatorics.Parentheses(3).Order(StringComparer.Ordinal));
        Assert.Equal([""], Combinatorics.Parentheses(0));
    }
}
