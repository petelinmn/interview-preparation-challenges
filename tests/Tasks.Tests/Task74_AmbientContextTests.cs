using Tasks.Task74_AmbientContext;

namespace Tasks.Tests;

public class Task74_AmbientContextTests
{
    [Fact]
    public void NoContext_IsNull() => Assert.Null(RequestContext.CurrentUser);

    [Fact]
    public void Begin_SetsAndDisposeRestores()
    {
        using (RequestContext.Begin("alice"))
        {
            Assert.Equal("alice", RequestContext.CurrentUser);
        }

        Assert.Null(RequestContext.CurrentUser);
    }

    [Fact]
    public void NestedScopes_RestorePrevious()
    {
        using var outer = RequestContext.Begin("outer");
        using (RequestContext.Begin("inner"))
        {
            Assert.Equal("inner", RequestContext.CurrentUser);
        }

        Assert.Equal("outer", RequestContext.CurrentUser);
    }

    [Fact]
    public void Dispose_IsIdempotent()
    {
        using var outer = RequestContext.Begin("outer");
        var inner = RequestContext.Begin("inner");

        inner.Dispose();
        using var other = RequestContext.Begin("other");
        inner.Dispose(); // повторный Dispose не должен откатить «other»

        Assert.Equal("other", RequestContext.CurrentUser);
    }

    [Fact(Timeout = 10000)]
    public async Task ValueFlowsThroughAwaitAndIntoChildTasks()
    {
        using var scope = RequestContext.Begin("bob");

        await Task.Delay(10);
        var afterAwait = RequestContext.CurrentUser;
        var inChild = await Task.Run(() => RequestContext.CurrentUser);

        Assert.Equal("bob", afterAwait);
        Assert.Equal("bob", inChild);
    }

    [Fact(Timeout = 10000)]
    public async Task ChildChanges_AreNotVisibleToParent()
    {
        using var scope = RequestContext.Begin("parent");

        await Task.Run(() =>
        {
            using var inner = RequestContext.Begin("child");
            Assert.Equal("child", RequestContext.CurrentUser);
        });

        Assert.Equal("parent", RequestContext.CurrentUser);
    }

    [Fact(Timeout = 10000)]
    public async Task ParallelFlows_SeeTheirOwnValues()
    {
        async Task<string?> Flow(string user)
        {
            using var scope = RequestContext.Begin(user);
            await Task.Delay(20);
            await Task.Yield();
            return RequestContext.CurrentUser;
        }

        var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(i => Flow($"user{i}")));

        Assert.Equal(Enumerable.Range(0, 10).Select(i => $"user{i}"), results);
    }

    [Fact]
    public void PerThreadCounter_EachThreadCountsItself()
    {
        using var counter = new PerThreadCounter();
        var results = new int[2][];
        var threads = Enumerable.Range(0, 2).Select(i => new Thread(() =>
        {
            results[i] = [counter.Increment(), counter.Increment(), counter.Increment()];
        })).ToList();

        threads.ForEach(t => t.Start());
        threads.ForEach(t => t.Join());

        Assert.Equal([1, 2, 3], results[0]);
        Assert.Equal([1, 2, 3], results[1]);
        Assert.Equal(1, counter.Increment()); // у этого потока свой счётчик
        Assert.Equal(7, counter.AllValues);
    }
}
