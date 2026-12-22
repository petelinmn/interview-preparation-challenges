using Tasks.InterviewTasks.Task112_Newsletter;

namespace Tasks.Tests;

public class Task112_NewsletterSenderTests
{
    private const int TimeoutMs = 10_000;

    private sealed class FakeUnsubscribes(params string[] unsubscribed) : IUnsubscribeList
    {
        public readonly List<string[]> Calls = new();

        public Task<IReadOnlySet<string>> GetUnsubscribed(IReadOnlyCollection<string> emails, CancellationToken cancellationToken)
        {
            Calls.Add(emails.ToArray());
            IReadOnlySet<string> result = unsubscribed.Where(emails.Contains).ToHashSet();
            return Task.FromResult(result);
        }
    }

    private sealed class FakeMailer : IMailer
    {
        public readonly List<IReadOnlyList<string>> Batches = new();
        public readonly List<string> Subjects = new();
        public Func<IReadOnlyList<string>, CancellationToken, Task>? Handler;

        public Task SendBatch(IReadOnlyList<string> recipients, string subject, CancellationToken cancellationToken)
        {
            Batches.Add(recipients);
            Subjects.Add(subject);
            return Handler?.Invoke(recipients, cancellationToken) ?? Task.CompletedTask;
        }
    }

    private static string[] Emails(int count) =>
        Enumerable.Range(1, count).Select(i => $"u{i}@x.com").ToArray();

    [Fact]
    public void Constructor_ValidatesArguments()
    {
        Assert.Throws<ArgumentNullException>(() => new NewsletterSender(null!, new FakeMailer()));
        Assert.Throws<ArgumentNullException>(() => new NewsletterSender(new FakeUnsubscribes(), null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => new NewsletterSender(new FakeUnsubscribes(), new FakeMailer(), 0));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task ValidatesArguments()
    {
        var sender = new NewsletterSender(new FakeUnsubscribes(), new FakeMailer());
        await Assert.ThrowsAsync<ArgumentNullException>(() => sender.SendAsync(null!, "Hi"));
        await Assert.ThrowsAsync<ArgumentException>(() => sender.SendAsync(["a@b.c"], ""));
        await Assert.ThrowsAsync<ArgumentException>(() => sender.SendAsync(["a@b.c"], "  "));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SendsToEveryone_WithSubject()
    {
        var mailer = new FakeMailer();
        var report = await new NewsletterSender(new FakeUnsubscribes(), mailer).SendAsync(["a@x.com", "b@x.com"], "News");

        Assert.Equal(2, report.Sent);
        Assert.Equal(["a@x.com", "b@x.com"], mailer.Batches.Single());
        Assert.Equal(["News"], mailer.Subjects);
        Assert.Empty(report.FailedRecipients);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NormalizesAndCountsDuplicates()
    {
        var mailer = new FakeMailer();
        var report = await new NewsletterSender(new FakeUnsubscribes(), mailer)
            .SendAsync([" Ann@X.com", "ann@x.com", "BOB@x.com", "ann@X.COM "], "News");

        Assert.Equal(["ann@x.com", "bob@x.com"], mailer.Batches.Single());
        Assert.Equal(2, report.Duplicates);
        Assert.Equal(2, report.Sent);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("no-at-sign")]
    [InlineData("@x.com")]
    [InlineData("ann@")]
    [InlineData("a@b@c")]
    public async Task InvalidAddresses_AreCounted_NotSent(string bad)
    {
        var mailer = new FakeMailer();
        var report = await new NewsletterSender(new FakeUnsubscribes(), mailer).SendAsync([bad, "ok@x.com"], "News");

        Assert.Equal(1, report.Invalid);
        Assert.Equal(["ok@x.com"], mailer.Batches.Single());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NullAddress_IsInvalid()
    {
        var mailer = new FakeMailer();
        var report = await new NewsletterSender(new FakeUnsubscribes(), mailer).SendAsync([null, "ok@x.com"], "News");
        Assert.Equal(1, report.Invalid);
        Assert.Equal(1, report.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Unsubscribed_AreSkipped_SingleLookupWithUniqueValidAddresses()
    {
        var unsubscribes = new FakeUnsubscribes("b@x.com");
        var mailer = new FakeMailer();

        var report = await new NewsletterSender(unsubscribes, mailer)
            .SendAsync(["a@x.com", "B@x.com", "junk", "a@x.com", "c@x.com"], "News");

        var call = Assert.Single(unsubscribes.Calls);
        Assert.Equal(["a@x.com", "b@x.com", "c@x.com"], call);
        Assert.Equal(["a@x.com", "c@x.com"], mailer.Batches.Single());
        Assert.Equal((2, 1, 1, 1), (report.Sent, report.Invalid, report.Duplicates, report.Unsubscribed));
        Assert.Empty(report.FailedRecipients);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NothingValid_NoLookup_NoSend()
    {
        var unsubscribes = new FakeUnsubscribes();
        var mailer = new FakeMailer();

        var report = await new NewsletterSender(unsubscribes, mailer).SendAsync(["junk", ""], "News");

        Assert.Empty(unsubscribes.Calls);
        Assert.Empty(mailer.Batches);
        Assert.Equal(2, report.Invalid);
        Assert.Equal(0, report.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EveryoneUnsubscribed_NoSend()
    {
        var mailer = new FakeMailer();
        var report = await new NewsletterSender(new FakeUnsubscribes("a@x.com"), mailer).SendAsync(["a@x.com"], "News");

        Assert.Empty(mailer.Batches);
        Assert.Equal(1, report.Unsubscribed);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SplitsIntoBatches_InOrder()
    {
        var mailer = new FakeMailer();
        var emails = Emails(7);

        var report = await new NewsletterSender(new FakeUnsubscribes(), mailer, batchSize: 3).SendAsync(emails, "News");

        Assert.Equal(3, mailer.Batches.Count);
        Assert.Equal(emails[..3], mailer.Batches[0]);
        Assert.Equal(emails[3..6], mailer.Batches[1]);
        Assert.Equal(emails[6..], mailer.Batches[2]);
        Assert.Equal(7, report.Sent);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task EachBatch_IsANewList()
    {
        var mailer = new FakeMailer();
        await new NewsletterSender(new FakeUnsubscribes(), mailer, batchSize: 2).SendAsync(Emails(6), "News");

        Assert.Equal(["u1@x.com", "u2@x.com"], mailer.Batches[0]);
        Assert.Equal(["u3@x.com", "u4@x.com"], mailer.Batches[1]);
        Assert.NotSame(mailer.Batches[0], mailer.Batches[1]);
        Assert.NotSame(mailer.Batches[1], mailer.Batches[2]);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task BatchesAreSequential()
    {
        var mailer = new FakeMailer();
        var active = 0;
        var maxActive = 0;
        mailer.Handler = async (_, _) =>
        {
            var now = Interlocked.Increment(ref active);
            maxActive = Math.Max(maxActive, now);
            await Task.Delay(10);
            Interlocked.Decrement(ref active);
        };

        await new NewsletterSender(new FakeUnsubscribes(), mailer, batchSize: 1).SendAsync(Emails(5), "News");
        Assert.Equal(1, maxActive);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task FailedBatch_IsReported_OthersContinue()
    {
        var mailer = new FakeMailer();
        mailer.Handler = (batch, _) => batch.Contains("u3@x.com")
            ? Task.FromException(new InvalidOperationException("smtp"))
            : Task.CompletedTask;

        var report = await new NewsletterSender(new FakeUnsubscribes(), mailer, batchSize: 2).SendAsync(Emails(6), "News");

        Assert.Equal(3, mailer.Batches.Count);
        Assert.Equal(4, report.Sent);
        Assert.Equal(["u3@x.com", "u4@x.com"], report.FailedRecipients);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancellation_Propagates_NotReportedAsFailure()
    {
        using var cts = new CancellationTokenSource();
        var mailer = new FakeMailer();
        mailer.Handler = (_, ct) =>
        {
            cts.Cancel();
            return Task.FromCanceled(ct);
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new NewsletterSender(new FakeUnsubscribes(), mailer, batchSize: 2).SendAsync(Emails(6), "News", cts.Token));

        Assert.Single(mailer.Batches);
    }
}
