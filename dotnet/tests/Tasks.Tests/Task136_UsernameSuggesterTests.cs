using Tasks.InterviewTasks.Task136_UsernameSuggestions;

namespace Tasks.Tests;

public class Task136_UsernameSuggesterTests
{
    private sealed class FakeDirectory : IUserDirectory
    {
        public HashSet<string> Taken = new(StringComparer.OrdinalIgnoreCase);
        public List<string[]> Requests = [];
        public Func<string, string>? ReturnAs;

        public Task<IReadOnlyCollection<string>> FindTakenAsync(
            IReadOnlyCollection<string> candidates, CancellationToken ct)
        {
            Requests.Add(candidates.ToArray());
            IReadOnlyCollection<string> result = candidates
                .Where(Taken.Contains)
                .Select(c => ReturnAs?.Invoke(c) ?? c)
                .ToList();
            return Task.FromResult(result);
        }
    }

    private readonly FakeDirectory _dir = new();

    private UsernameSuggester Create() => new(_dir);

    [Fact(Timeout = 10_000)]
    public async Task FreeName_ReturnedFirst_ThenNumbered()
    {
        var result = await Create().SuggestAsync("anna");

        Assert.Equal(["anna", "anna1", "anna2"], result);
        Assert.Single(_dir.Requests);
    }

    [Fact(Timeout = 10_000)]
    public async Task FirstBatch_HasTenCandidatesInOrder()
    {
        await Create().SuggestAsync("anna");

        Assert.Equal(
            ["anna", "anna1", "anna2", "anna3", "anna4", "anna5", "anna6", "anna7", "anna8", "anna9"],
            _dir.Requests[0]);
    }

    [Fact(Timeout = 10_000)]
    public async Task TakenNames_AreSkipped()
    {
        _dir.Taken = new(StringComparer.OrdinalIgnoreCase) { "anna", "anna2" };

        var result = await Create().SuggestAsync("anna", 3);

        Assert.Equal(["anna1", "anna3", "anna4"], result);
    }

    [Fact(Timeout = 10_000)]
    public async Task NextBatch_OnlyWhenNeeded()
    {
        _dir.Taken = new(StringComparer.OrdinalIgnoreCase) { "anna" };
        for (var i = 1; i <= 8; i++) _dir.Taken.Add($"anna{i}");

        var result = await Create().SuggestAsync("anna", 3);

        Assert.Equal(["anna9", "anna10", "anna11"], result);
        Assert.Equal(2, _dir.Requests.Count);
        Assert.Equal("anna10", _dir.Requests[1][0]);
        Assert.Equal("anna19", _dir.Requests[1][^1]);
    }

    [Fact(Timeout = 10_000)]
    public async Task StopsAsSoonAsEnoughFound()
    {
        var result = await Create().SuggestAsync("anna", 1);

        Assert.Equal(["anna"], result);
        Assert.Single(_dir.Requests);
    }

    [Fact(Timeout = 10_000)]
    public async Task Normalizes_Input()
    {
        var result = await Create().SuggestAsync("  Anna Ivanova-Петрова!  ", 1);

        Assert.Equal(["annaivanova"], result);
    }

    [Fact(Timeout = 10_000)]
    public async Task KeepsUnderscoreAndDot()
    {
        var result = await Create().SuggestAsync("A_n.na", 1);

        Assert.Equal(["a_n.na"], result);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    [InlineData("!!!")]
    [InlineData("Иван")]
    public async Task TooShortAfterNormalization_Throws(string desired)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Create().SuggestAsync(desired));
        Assert.Empty(_dir.Requests);
    }

    [Fact(Timeout = 10_000)]
    public async Task InvalidCount_Throws()
    {
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Create().SuggestAsync("anna", 0));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Create().SuggestAsync("anna", 11));
    }

    [Fact(Timeout = 10_000)]
    public async Task LongName_TruncatedTo20_AndSuffixFits()
    {
        var long22 = new string('a', 22);
        _dir.Taken = new(StringComparer.OrdinalIgnoreCase) { new string('a', 20) };

        var result = await Create().SuggestAsync(long22, 2);

        Assert.Equal([new string('a', 19) + "1", new string('a', 19) + "2"], result);
        Assert.All(_dir.Requests.SelectMany(r => r), c => Assert.True(c.Length <= 20));
    }

    [Fact(Timeout = 10_000)]
    public async Task TwoDigitSuffix_ShortensLongName()
    {
        var twenty = new string('b', 20);
        _dir.Taken = new(StringComparer.OrdinalIgnoreCase) { twenty };
        for (var i = 1; i <= 9; i++) _dir.Taken.Add(new string('b', 19) + i);

        var result = await Create().SuggestAsync(twenty, 1);

        Assert.Equal([new string('b', 18) + "10"], result);
    }

    [Fact(Timeout = 10_000)]
    public async Task TakenComparison_IgnoresCase()
    {
        _dir.Taken = new(StringComparer.OrdinalIgnoreCase) { "anna" };
        _dir.ReturnAs = c => c.ToUpperInvariant();

        var result = await Create().SuggestAsync("anna", 1);

        Assert.Equal(["anna1"], result);
    }

    [Fact(Timeout = 10_000)]
    public async Task EverythingTaken_ReturnsFewerAfterMaxBatches()
    {
        _dir.Taken = new(StringComparer.OrdinalIgnoreCase) { "anna" };
        for (var i = 1; i <= 97; i++) _dir.Taken.Add($"anna{i}");

        var result = await Create().SuggestAsync("anna", 3);

        Assert.Equal(UsernameSuggester.MaxBatches, _dir.Requests.Count);
        Assert.Equal(["anna98", "anna99"], result);
    }
}
