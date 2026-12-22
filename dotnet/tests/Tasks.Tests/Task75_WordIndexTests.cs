using Tasks.Task75_ConcurrentDictionary;

namespace Tasks.Tests;

public class Task75_WordIndexTests
{
    private static void RunOnThreads(int threads, Action<int> body)
    {
        using var start = new ManualResetEventSlim(false);
        var tasks = Enumerable.Range(0, threads)
            .Select(i => Task.Factory.StartNew(() =>
            {
                start.Wait();
                body(i);
            }, TaskCreationOptions.LongRunning))
            .ToArray();

        start.Set();
        Assert.True(Task.WaitAll(tasks, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public void WordCounter_CountsIgnoringCase()
    {
        var counter = new WordCounter();

        counter.Add("Cat");
        counter.Add("cat");
        counter.Add("DOG");

        Assert.Equal(2, counter.Get("CAT"));
        Assert.Equal(1, counter.Get("dog"));
        Assert.Equal(0, counter.Get("bird"));
        Assert.Equal(new Dictionary<string, int> { ["cat"] = 2, ["dog"] = 1 }, counter.Snapshot());
    }

    [Fact]
    public void WordCounter_NoLostUpdates()
    {
        var counter = new WordCounter();

        RunOnThreads(8, _ =>
        {
            for (var i = 0; i < 1000; i++) counter.Add("word");
        });

        Assert.Equal(8000, counter.Get("word"));
    }

    [Fact]
    public void WordCounter_Snapshot_IsACopy()
    {
        var counter = new WordCounter();
        counter.Add("a");

        var snapshot = counter.Snapshot();
        counter.Add("a");

        Assert.Equal(1, snapshot["a"]);
    }

    [Fact]
    public void OncePerKey_CallsFactoryOncePerKey_UnderRace()
    {
        var store = new OncePerKey<string, object>();
        var calls = 0;

        var results = new object[16];
        RunOnThreads(16, i => results[i] = store.GetOrAdd("k", _ =>
        {
            Interlocked.Increment(ref calls);
            Thread.Sleep(50);
            return new object();
        }));

        Assert.Equal(1, calls);
        Assert.Single(results.Distinct());
    }

    [Fact]
    public void OncePerKey_DifferentKeysAreIndependent()
    {
        var store = new OncePerKey<int, string>();

        Assert.Equal("1", store.GetOrAdd(1, k => k.ToString()));
        Assert.Equal("2", store.GetOrAdd(2, k => k.ToString()));
        Assert.Equal("1", store.GetOrAdd(1, _ => "другое"));
    }

    [Fact]
    public void OncePerKey_FactoryFailure_DoesNotPoisonKey()
    {
        var store = new OncePerKey<string, int>();

        Assert.Throws<InvalidOperationException>(
            () => store.GetOrAdd("k", _ => throw new InvalidOperationException("сбой")));

        Assert.Equal(5, store.GetOrAdd("k", _ => 5));
    }
}
