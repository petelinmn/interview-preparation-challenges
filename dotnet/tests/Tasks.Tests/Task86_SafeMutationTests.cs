using Tasks.Task86_Mutation;

namespace Tasks.Tests;

public class Task86_SafeMutationTests
{
    [Fact]
    public void RemoveWhere_RemovesMatchingAndKeepsOrder()
    {
        var list = new List<int> { 1, 2, 3, 4, 5, 6, 7 };

        var removed = SafeMutation.RemoveWhere(list, x => x % 2 == 0);

        Assert.Equal(3, removed);
        Assert.Equal([1, 3, 5, 7], list);
    }

    [Theory]
    [InlineData(new int[0], 0)]
    [InlineData(new[] { 1, 3 }, 0)]
    [InlineData(new[] { 2, 4 }, 2)]
    public void RemoveWhere_EdgeCases(int[] input, int expectedRemoved)
    {
        var list = input.ToList();

        Assert.Equal(expectedRemoved, SafeMutation.RemoveWhere(list, x => x % 2 == 0));
        Assert.All(list, x => Assert.True(x % 2 != 0));
    }

    [Fact]
    public void RemoveWhere_CallsPredicateOncePerElement()
    {
        var list = Enumerable.Range(0, 100).ToList();
        var calls = 0;

        SafeMutation.RemoveWhere(list, x =>
        {
            calls++;
            return x % 3 == 0;
        });

        Assert.Equal(100, calls);
    }

    [Fact]
    public void RemoveEntries_RemovesMatching()
    {
        var dict = new Dictionary<string, int> { ["a"] = 1, ["b"] = 2, ["c"] = 3, ["d"] = 4 };

        var removed = SafeMutation.RemoveEntries(dict, (_, v) => v % 2 == 0);

        Assert.Equal(2, removed);
        Assert.Equal(["a", "c"], dict.Keys.OrderBy(k => k));
    }

    [Fact]
    public void EventBus_DeliversInSubscriptionOrder()
    {
        var bus = new EventBus<int>();
        var log = new List<string>();
        bus.Subscribe(x => log.Add($"a{x}"));
        bus.Subscribe(x => log.Add($"b{x}"));

        bus.Publish(1);

        Assert.Equal(["a1", "b1"], log);
    }

    [Fact]
    public void EventBus_Unsubscribe_StopsDelivery_AndIsIdempotent()
    {
        var bus = new EventBus<int>();
        var count = 0;
        var subscription = bus.Subscribe(_ => count++);

        bus.Publish(1);
        subscription.Dispose();
        subscription.Dispose();
        bus.Publish(2);

        Assert.Equal(1, count);
    }

    [Fact]
    public void EventBus_HandlerMayUnsubscribeItself_DuringPublish()
    {
        var bus = new EventBus<int>();
        var log = new List<string>();
        IDisposable? self = null;
        self = bus.Subscribe(x =>
        {
            log.Add("once");
            self!.Dispose();
        });
        bus.Subscribe(x => log.Add("other"));

        bus.Publish(1);
        bus.Publish(2);

        Assert.Equal(["once", "other", "other"], log);
    }

    [Fact]
    public void EventBus_SubscriptionAddedDuringPublish_SeesOnlyNextOnes()
    {
        var bus = new EventBus<int>();
        var late = 0;
        var added = false;
        bus.Subscribe(_ =>
        {
            if (added) return;
            added = true;
            bus.Subscribe(_ => late++);
        });

        bus.Publish(1);
        Assert.Equal(0, late);

        bus.Publish(2);
        Assert.Equal(1, late);
    }

    [Fact]
    public void EventBus_UnsubscribedByAnotherHandler_StillGetsCurrentMessage_ButNotNext()
    {
        var bus = new EventBus<int>();
        var second = 0;
        IDisposable? secondSubscription = null;
        bus.Subscribe(_ => secondSubscription!.Dispose());
        secondSubscription = bus.Subscribe(_ => second++);

        bus.Publish(1);
        bus.Publish(2);

        Assert.Equal(1, second);
    }

    [Fact]
    public void EventBus_FailingHandler_DoesNotStopOthers_AndErrorsAreAggregated()
    {
        var bus = new EventBus<int>();
        var reached = false;
        bus.Subscribe(_ => throw new InvalidOperationException("one"));
        bus.Subscribe(_ => reached = true);
        bus.Subscribe(_ => throw new ArgumentException("two"));

        var ex = Assert.Throws<AggregateException>(() => bus.Publish(1));

        Assert.True(reached);
        Assert.Equal(2, ex.InnerExceptions.Count);
    }

    [Fact]
    public void EventBus_ConcurrentSubscribePublish_DoesNotThrow()
    {
        var bus = new EventBus<int>();
        var delivered = 0;
        var tasks = Enumerable.Range(0, 4).Select(_ => Task.Factory.StartNew(() =>
        {
            for (var i = 0; i < 500; i++)
            {
                var subscription = bus.Subscribe(_ => Interlocked.Increment(ref delivered));
                bus.Publish(i);
                subscription.Dispose();
            }
        }, TaskCreationOptions.LongRunning)).ToArray();

        Assert.True(Task.WaitAll(tasks, TimeSpan.FromSeconds(20)));
        Assert.True(delivered >= 2000);
    }
}
