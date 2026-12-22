using Tasks.Task41_Delegates;

namespace Tasks.Tests;

public class Task41_ObservableCounterTests
{
    [Fact]
    public void NewCounter_IsZero() => Assert.Equal(0, new ObservableCounter().Value);

    [Fact]
    public void Changed_IsRaisedAfterChange_WithNewValue_AndSender()
    {
        var counter = new ObservableCounter();
        var raised = new List<(object? Sender, int Value, int CounterValue)>();
        counter.Changed += (sender, value) => raised.Add((sender, value, counter.Value));

        counter.Increment();
        counter.Add(5);

        Assert.Equal(2, raised.Count);
        Assert.Same(counter, raised[0].Sender);
        Assert.Equal((1, 1), (raised[0].Value, raised[0].CounterValue));
        Assert.Equal((6, 6), (raised[1].Value, raised[1].CounterValue));
    }

    [Fact]
    public void Changed_IsNotRaised_WhenNothingChanges()
    {
        var counter = new ObservableCounter();
        var raised = 0;
        counter.Changed += (_, _) => raised++;

        counter.Add(0);
        counter.Reset();
        counter.Increment();
        counter.Reset();
        counter.Reset();

        Assert.Equal(2, raised);
        Assert.Equal(0, counter.Value);
    }

    [Fact]
    public void Reset_RaisesEventWithZero()
    {
        var counter = new ObservableCounter();
        counter.Add(4);
        var values = new List<int>();
        counter.Changed += (_, value) => values.Add(value);

        counter.Reset();

        Assert.Equal([0], values);
    }

    [Fact]
    public void MultipleSubscribers_AndUnsubscribe()
    {
        var counter = new ObservableCounter();
        var first = 0;
        var second = 0;
        EventHandler<int> firstHandler = (_, _) => first++;
        counter.Changed += firstHandler;
        counter.Changed += (_, _) => second++;

        counter.Increment();
        counter.Changed -= firstHandler;
        counter.Increment();

        Assert.Equal(1, first);
        Assert.Equal(2, second);
    }

    [Fact]
    public void Compose_AppliesStepsLeftToRight()
    {
        var f = Functional.Compose<int>(x => x + 1, x => x * 2);

        Assert.Equal(8, f(3));
        Assert.Equal("[a]!", Functional.Compose<string>(s => $"[{s}]", s => s + "!")("a"));
    }

    [Fact]
    public void Compose_WithoutSteps_IsIdentity() => Assert.Equal(42, Functional.Compose<int>()(42));

    [Fact]
    public void MakeCounter_CountsUp_AndCountersAreIndependent()
    {
        var a = Functional.MakeCounter();
        var b = Functional.MakeCounter(10);

        var A = new[] { a(), a(), a() };
        var B =  new[] { b(), b() };
        
        Assert.Equal([0, 1, 2], A);
        Assert.Equal([10, 11], B);
        Assert.Equal(3, a());
    }
}
