using Tasks.Task12_RingBuffer;

namespace Tasks.Tests;

public class Task12_RingBufferTests
{
    // ------------------------------------------------------------- аргументы

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Ctor_InvalidCapacity_Throws(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new RingBuffer<int>(capacity));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Indexer_OutOfRange_Throws(int index)
    {
        var buffer = new RingBuffer<int>(3);
        buffer.Add(10);
        buffer.Add(20);

        Assert.Throws<ArgumentOutOfRangeException>(() => buffer[index]);
    }

    // --------------------------------------------------------------- базовое

    [Fact]
    public void NewBuffer_IsEmpty()
    {
        var buffer = new RingBuffer<int>(5);

        Assert.Equal(5, buffer.Capacity);
        Assert.Equal(0, buffer.Count);
        Assert.Empty(buffer);
        Assert.Throws<ArgumentOutOfRangeException>(() => buffer[0]);
    }

    [Fact]
    public void Add_BelowCapacity_KeepsAll_InOrder()
    {
        var buffer = new RingBuffer<int>(5);
        buffer.Add(1);
        buffer.Add(2);
        buffer.Add(3);

        Assert.Equal(3, buffer.Count);
        Assert.Equal([1, 2, 3], buffer);
        Assert.Equal(1, buffer[0]);
        Assert.Equal(3, buffer[2]);
    }

    [Fact]
    public void Add_ExactlyCapacity_KeepsAll()
    {
        var buffer = new RingBuffer<int>(3);
        buffer.Add(1);
        buffer.Add(2);
        buffer.Add(3);

        Assert.Equal(3, buffer.Count);
        Assert.Equal([1, 2, 3], buffer);
    }

    // ------------------------------------------------------------ вытеснение

    [Fact]
    public void Add_OverCapacity_OverwritesOldest()
    {
        var buffer = new RingBuffer<int>(3);
        for (var i = 1; i <= 4; i++)
            buffer.Add(i);

        Assert.Equal(3, buffer.Count);
        Assert.Equal([2, 3, 4], buffer);
        Assert.Equal(2, buffer[0]);
        Assert.Equal(4, buffer[2]);
    }

    [Fact]
    public void Add_ManyTimesOverCapacity_KeepsLastN()
    {
        var buffer = new RingBuffer<int>(4);
        for (var i = 1; i <= 23; i++)
            buffer.Add(i);

        Assert.Equal([20, 21, 22, 23], buffer);
        for (var i = 0; i < 4; i++)
            Assert.Equal(20 + i, buffer[i]);
    }

    [Fact]
    public void Capacity1_KeepsOnlyLast()
    {
        var buffer = new RingBuffer<string>(1);
        buffer.Add("a");
        buffer.Add("b");
        buffer.Add("c");

        Assert.Equal(1, buffer.Count);
        Assert.Equal("c", buffer[0]);
        Assert.Equal(["c"], buffer);
    }

    // --------------------------------------------------------------- Clear

    [Fact]
    public void Clear_EmptiesBuffer_AndItIsReusable()
    {
        var buffer = new RingBuffer<int>(3);
        for (var i = 1; i <= 5; i++)
            buffer.Add(i);

        buffer.Clear();

        Assert.Equal(0, buffer.Count);
        Assert.Equal(3, buffer.Capacity);
        Assert.Empty(buffer);

        buffer.Add(10);
        buffer.Add(20);
        Assert.Equal([10, 20], buffer);
        Assert.Equal(10, buffer[0]);
    }

    [Fact]
    public void Clear_ReleasesReferences()
    {
        // Буфер не должен держать объекты после Clear — иначе GC их не соберёт.
        var buffer = new RingBuffer<object>(2);
        var weak = AddGarbage(buffer);

        buffer.Clear();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        Assert.False(weak.IsAlive, "RingBuffer still references the item after Clear()");
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
    private static WeakReference AddGarbage(RingBuffer<object> buffer)
    {
        var item = new object();
        buffer.Add(item);
        return new WeakReference(item);
    }

    // ---------------------------------------------------------------- разное

    [Fact]
    public void NullValues_AreSupported()
    {
        var buffer = new RingBuffer<string?>(2);
        buffer.Add(null);
        buffer.Add("x");

        Assert.Null(buffer[0]);
        Assert.Equal([null, "x"], buffer);
    }

    [Fact]
    public void Enumeration_CanBeRepeated_AndWorksWithLinq()
    {
        var buffer = new RingBuffer<int>(3);
        for (var i = 1; i <= 5; i++)
            buffer.Add(i);

        Assert.Equal(12, buffer.Sum());
        Assert.Equal(12, buffer.Sum());
        Assert.Equal([5, 4, 3], buffer.Reverse());
    }

    // ------------------------------------------- сверка с эталонной моделью

    [Theory]
    [InlineData(1, 1)]
    [InlineData(3, 2)]
    [InlineData(7, 3)]
    public void RandomOperations_MatchListModel(int capacity, int seed)
    {
        var buffer = new RingBuffer<int>(capacity);
        var model = new List<int>();
        var rnd = new Random(seed);

        for (var i = 0; i < 5_000; i++)
        {
            if (rnd.Next(50) == 0)
            {
                buffer.Clear();
                model.Clear();
            }
            else
            {
                buffer.Add(i);
                model.Add(i);
                if (model.Count > capacity)
                    model.RemoveAt(0);
            }

            Assert.Equal(model.Count, buffer.Count);
            Assert.Equal(model, buffer);
            if (model.Count > 0)
            {
                var index = rnd.Next(model.Count);
                Assert.Equal(model[index], buffer[index]);
            }
        }
    }

    // ------------------------------------------------------- производительность

    [Fact(Timeout = 5_000)]
    public async Task Add_IsConstantTime_EvenForLargeBuffer()
    {
        // Если Add сдвигает массив (RemoveAt(0) / Array.Copy), это ~10^11 операций.
        const int capacity = 100_000;
        var buffer = new RingBuffer<int>(capacity);

        await Task.Run(() =>
        {
            for (var i = 0; i < 2_000_000; i++)
                buffer.Add(i);
        });

        Assert.Equal(capacity, buffer.Count);
        var t = buffer[0];
        Assert.Equal(2_000_000 - capacity, buffer[0]);
        Assert.Equal(2_000_000 - 1, buffer[capacity - 1]);
    }

    // ------------------------------------------------------ долгая работа

    [Fact(Timeout = 120_000)]
    public async Task MoreThanIntMaxValueAdds_BufferKeepsWorking()
    {
        // Буфер живёт столько же, сколько сервис. При 1000 Add в секунду
        // int.MaxValue вызовов наберётся примерно за 25 дней.
        // Если внутри есть счётчик "сколько всего добавлено" типа int, он переполнится:
        // Count станет отрицательным, а индекс массива уйдёт за границы.
        // (Тест медленный, несколько секунд: Add действительно вызывается 2^31 + 5 раз.)
        const long total = int.MaxValue + 5L;
        var buffer = new RingBuffer<long>(3);

        await Task.Run(() =>
        {
            for (var i = 0L; i < total; i++)
                buffer.Add(i);
        });

        Assert.Equal(3, buffer.Count);
        Assert.Equal([total - 3, total - 2, total - 1], buffer);
        Assert.Equal(total - 3, buffer[0]);
        Assert.Equal(total - 1, buffer[2]);
    }

    [Fact(Timeout = 5_000)]
    public async Task AddDuringEnumeration_DoesNotLoopForever()
    {
        // Менять коллекцию внутри foreach — ошибка вызывающего кода, но реагировать
        // на неё бесконечным циклом нельзя. Подойдёт любое из двух поведений:
        //   • перечисление завершилось (выдав не больше Capacity элементов);
        //   • InvalidOperationException, как у List<T>.
        var buffer = new RingBuffer<int>(3);
        buffer.Add(1);
        buffer.Add(2);
        buffer.Add(3);

        var yielded = await Task.Run(() =>
        {
            var count = 0;
            try
            {
                foreach (var item in buffer)
                {
                    buffer.Add(item * 10);
                    if (++count > 1_000)
                        break; // защита самого теста от зависания
                }
            }
            catch (InvalidOperationException)
            {
            }
            return count;
        });

        Assert.InRange(yielded, 0, buffer.Capacity);
    }
}
