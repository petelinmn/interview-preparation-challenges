using Tasks.InterviewTasks.Task130_ReviewSubmission;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task130_ReviewServiceTests
{
    private sealed class FakePurchases : IPurchaseHistory
    {
        public bool Delivered = true;
        public int Calls;
        public CancellationToken LastToken;

        public Task<bool> HasDeliveredAsync(long userId, string productId, CancellationToken ct)
        {
            Calls++;
            LastToken = ct;
            return Task.FromResult(Delivered);
        }
    }

    private sealed class FakeStore : IReviewStore
    {
        public bool Exists;
        public int ExistsCalls;
        public List<Review> Added = [];
        public Exception? AddError;

        public Task<bool> ExistsAsync(long userId, string productId, CancellationToken ct)
        {
            ExistsCalls++;
            return Task.FromResult(Exists);
        }

        public Task AddAsync(Review review, CancellationToken ct)
        {
            if (AddError is not null) throw AddError;
            Added.Add(review);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeModerator : ITextModerator
    {
        public int Calls;
        public bool ContainsBannedWords(string text)
        {
            Calls++;
            return text.Contains("spam", StringComparison.OrdinalIgnoreCase);
        }
    }

    private readonly FakePurchases _purchases = new();
    private readonly FakeStore _store = new();
    private readonly FakeModerator _moderator = new();
    private readonly ManualTimeProvider _time = new();

    private ReviewService Create() => new(_purchases, _store, _moderator, _time);

    [Fact(Timeout = 10_000)]
    public async Task Happy_Publishes()
    {
        var result = await Create().SubmitAsync(1, "p1", 5, "  Отлично  ");

        Assert.Equal(ReviewStatus.Published, result.Status);
        var review = Assert.Single(_store.Added);
        Assert.Equal("Отлично", review.Text);
        Assert.Equal(5, review.Rating);
        Assert.Equal(_time.GetUtcNow(), review.CreatedAt);
        Assert.Equal(review, result.Review);
    }

    [Fact(Timeout = 10_000)]
    public async Task EmptyText_BecomesNull_AndIsAllowed()
    {
        var result = await Create().SubmitAsync(1, "p1", 4, "   ");

        Assert.Equal(ReviewStatus.Published, result.Status);
        Assert.Null(Assert.Single(_store.Added).Text);
        Assert.Equal(0, _moderator.Calls);
    }

    [Fact(Timeout = 10_000)]
    public async Task InvalidArguments_ThrowBeforeAnyCall()
    {
        var service = Create();

        await Assert.ThrowsAnyAsync<ArgumentException>(() => service.SubmitAsync(1, " ", 3, null));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SubmitAsync(1, "p", 0, null));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => service.SubmitAsync(1, "p", 6, null));
        Assert.Equal(0, _purchases.Calls);
        Assert.Equal(0, _store.ExistsCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task TooLongText_Rejected_NoCalls()
    {
        var result = await Create().SubmitAsync(1, "p1", 3, new string('x', 2001));

        Assert.Equal(ReviewStatus.Rejected, result.Status);
        Assert.Equal(0, _purchases.Calls);
        Assert.Empty(_store.Added);
    }

    [Fact(Timeout = 10_000)]
    public async Task MaxLengthAfterTrim_IsAllowed()
    {
        var result = await Create().SubmitAsync(1, "p1", 3, "  " + new string('x', 2000) + "  ");

        Assert.Equal(ReviewStatus.Published, result.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task BannedWords_Rejected_NoCalls()
    {
        var result = await Create().SubmitAsync(1, "p1", 3, "это SPAM");

        Assert.Equal(ReviewStatus.Rejected, result.Status);
        Assert.Equal(0, _purchases.Calls);
        Assert.Equal(0, _store.ExistsCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task NotDelivered_NotPurchased_StopsChain()
    {
        _purchases.Delivered = false;

        var result = await Create().SubmitAsync(1, "p1", 3, "ok");

        Assert.Equal(ReviewStatus.NotPurchased, result.Status);
        Assert.Equal(0, _store.ExistsCalls);
        Assert.Empty(_store.Added);
    }

    [Fact(Timeout = 10_000)]
    public async Task Duplicate_AlreadyReviewed()
    {
        _store.Exists = true;

        var result = await Create().SubmitAsync(1, "p1", 3, "ok");

        Assert.Equal(ReviewStatus.AlreadyReviewed, result.Status);
        Assert.Empty(_store.Added);
    }

    [Fact(Timeout = 10_000)]
    public async Task StoreError_Propagates()
    {
        _store.AddError = new InvalidOperationException("db");

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().SubmitAsync(1, "p1", 3, "ok"));
    }

    [Fact(Timeout = 10_000)]
    public async Task CancellationToken_IsPassedToDependencies()
    {
        using var cts = new CancellationTokenSource();

        await Create().SubmitAsync(1, "p1", 3, "ok", cts.Token);

        Assert.Equal(cts.Token, _purchases.LastToken);
    }
}
