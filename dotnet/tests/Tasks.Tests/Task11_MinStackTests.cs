using Tasks.Task11_MinStack;

namespace Tasks.Tests;

public class Task11_MinStackTests
{
    // ------------------------------------------------------------ пустой стек

    [Fact]
    public void EmptyStack_Throws()
    {
        var stack = new MinStack<int>();

        Assert.Equal(0, stack.Count);
        Assert.Throws<InvalidOperationException>(() => stack.Pop());
        Assert.Throws<InvalidOperationException>(() => stack.Peek());
        Assert.Throws<InvalidOperationException>(() => stack.GetMin());
    }

    [Fact]
    public void StackBecomesEmptyAgain_Throws()
    {
        var stack = new MinStack<int>();
        stack.Push(1);
        stack.Pop();

        Assert.Throws<InvalidOperationException>(() => stack.GetMin());
    }

    // --------------------------------------------------------------- стек

    [Fact]
    public void Lifo_Order()
    {
        var stack = new MinStack<int>();
        stack.Push(1);
        stack.Push(2);
        stack.Push(3);

        Assert.Equal(3, stack.Count);
        Assert.Equal(3, stack.Pop());
        Assert.Equal(2, stack.Pop());
        Assert.Equal(1, stack.Pop());
        Assert.Equal(0, stack.Count);
    }

    [Fact]
    public void Peek_DoesNotRemove()
    {
        var stack = new MinStack<string>();
        stack.Push("a");

        Assert.Equal("a", stack.Peek());
        Assert.Equal("a", stack.Peek());
        Assert.Equal(1, stack.Count);
    }

    // ------------------------------------------------------------- минимум

    [Fact]
    public void GetMin_SingleElement()
    {
        var stack = new MinStack<int>();
        stack.Push(5);

        Assert.Equal(5, stack.GetMin());
    }

    [Fact]
    public void GetMin_TracksNewMinimum()
    {
        var stack = new MinStack<int>();

        stack.Push(5);
        Assert.Equal(5, stack.GetMin());
        stack.Push(7);
        Assert.Equal(5, stack.GetMin());
        stack.Push(3);
        Assert.Equal(3, stack.GetMin());
        stack.Push(4);
        Assert.Equal(3, stack.GetMin());
    }

    [Fact]
    public void GetMin_RollsBack_AfterPoppingMinimum()
    {
        var stack = new MinStack<int>();
        stack.Push(3);
        stack.Push(1);

        stack.Pop();

        Assert.Equal(3, stack.GetMin());
    }

    [Fact]
    public void GetMin_DoesNotRemove()
    {
        var stack = new MinStack<int>();
        stack.Push(2);
        stack.Push(1);

        Assert.Equal(1, stack.GetMin());
        Assert.Equal(2, stack.Count);
        Assert.Equal(1, stack.Peek());
    }

    [Fact]
    public void DuplicateMinimums()
    {
        var stack = new MinStack<int>();
        stack.Push(2);
        stack.Push(1);
        stack.Push(1);

        stack.Pop();
        Assert.Equal(1, stack.GetMin()); // второй "1" ещё в стеке

        stack.Pop();
        Assert.Equal(2, stack.GetMin());
    }

    [Fact]
    public void DecreasingThenIncreasing()
    {
        var stack = new MinStack<int>();
        foreach (var x in new[] { 5, 4, 3, 2, 1 })
            stack.Push(x);

        for (var expected = 1; expected <= 5; expected++)
        {
            Assert.Equal(expected, stack.GetMin());
            stack.Pop();
        }
    }

    [Fact]
    public void NegativeNumbers_AndExtremes()
    {
        var stack = new MinStack<int>();
        stack.Push(0);
        stack.Push(int.MinValue);
        stack.Push(int.MaxValue);
        stack.Push(-1);

        Assert.Equal(int.MinValue, stack.GetMin());
        stack.Pop();
        stack.Pop();
        stack.Pop();
        Assert.Equal(0, stack.GetMin());
    }

    [Fact]
    public void CustomComparer_IsUsed()
    {
        // "Минимум" по длине строки
        var stack = new MinStack<string>(Comparer<string>.Create((a, b) => a.Length.CompareTo(b.Length)));
        stack.Push("medium");
        stack.Push("a");
        stack.Push("longest one");

        Assert.Equal("a", stack.GetMin());
        stack.Pop();
        stack.Pop();
        Assert.Equal("medium", stack.GetMin());
    }

    [Fact]
    public void Strings_UseDefaultComparer()
    {
        var stack = new MinStack<string>();
        stack.Push("pear");
        stack.Push("apple");
        stack.Push("melon");

        Assert.Equal("apple", stack.GetMin());
    }

    // ------------------------------------------- сверка с эталонной моделью

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void RandomOperations_MatchNaiveModel(int seed)
    {
        var stack = new MinStack<int>();
        var model = new List<int>();
        var rnd = new Random(seed);

        for (var i = 0; i < 10_000; i++)
        {
            if (model.Count == 0 || rnd.Next(3) > 0)
            {
                var value = rnd.Next(-20, 20); // узкий диапазон — много дубликатов
                stack.Push(value);
                model.Add(value);
            }
            else
            {
                Assert.Equal(model[^1], stack.Pop());
                model.RemoveAt(model.Count - 1);
            }

            Assert.Equal(model.Count, stack.Count);
            if (model.Count > 0)
            {
                Assert.Equal(model.Min(), stack.GetMin());
                Assert.Equal(model[^1], stack.Peek());
            }
        }
    }

    // ------------------------------------------------------- производительность

    [Fact(Timeout = 5_000)]
    public async Task GetMin_IsConstantTime()
    {
        // 200 000 элементов и GetMin после каждого Push.
        // Перебор стека в GetMin — это ~2 * 10^10 сравнений, в таймаут не уложится.
        const int count = 200_000;
        var stack = new MinStack<int>();

        await Task.Run(() =>
        {
            for (var i = count; i > 0; i--)
            {
                stack.Push(i);
                Assert.Equal(i, stack.GetMin());
            }

            for (var i = 1; i < count; i++)
            {
                stack.Pop();
                Assert.Equal(i + 1, stack.GetMin());
            }
        });
    }
}
