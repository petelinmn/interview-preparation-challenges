using Tasks.Task76_TaskPitfalls;

namespace Tasks.Tests;

public class Task76_TaskPitfallsTests
{
    [Fact(Timeout = 10000)]
    public async Task CollectErrors_ReturnsAllMessages_InOrder()
    {
        List<Func<Task>> operations =
        [
            async () =>
            {
                await Task.Delay(60);
                throw new InvalidOperationException("first");
            },
            () => Task.CompletedTask,
            async () =>
            {
                await Task.Delay(5);
                throw new ArgumentException("third");
            },
        ];

        var errors = await TaskPitfalls.CollectErrorsAsync(operations);

        Assert.Equal(["first", "third"], errors);
    }

    [Fact(Timeout = 10000)]
    public async Task CollectErrors_WaitsForSlowOperationsEvenAfterFailure()
    {
        var finished = false;
        List<Func<Task>> operations =
        [
            () => Task.FromException(new Exception("fast")),
            async () =>
            {
                await Task.Delay(100);
                finished = true;
            },
        ];

        var errors = await TaskPitfalls.CollectErrorsAsync(operations);

        Assert.Equal(["fast"], errors);
        Assert.True(finished);
    }

    [Fact(Timeout = 10000)]
    public async Task CollectErrors_SynchronousThrowCountsAsFailure()
    {
        List<Func<Task>> operations =
        [
            () => throw new InvalidOperationException("sync"),
            () => Task.CompletedTask,
        ];

        Assert.Equal(["sync"], await TaskPitfalls.CollectErrorsAsync(operations));
    }

    [Fact(Timeout = 10000)]
    public async Task CollectErrors_NoFailures_EmptyList()
    {
        var errors = await TaskPitfalls.CollectErrorsAsync([() => Task.CompletedTask, () => Task.Delay(5)]);

        Assert.Empty(errors);
    }

    [Fact]
    public void FireAndForget_ReturnsImmediately_AndRunsWork()
    {
        var done = new ManualResetEventSlim(false);

        TaskPitfalls.FireAndForget(async () =>
        {
            await Task.Delay(50);
            done.Set();
        }, _ => { });

        Assert.False(done.IsSet);
        Assert.True(done.Wait(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void FireAndForget_ReportsAsyncError()
    {
        Exception? caught = null;
        var reported = new ManualResetEventSlim(false);

        TaskPitfalls.FireAndForget(async () =>
        {
            await Task.Delay(10);
            throw new InvalidOperationException("late");
        }, ex =>
        {
            caught = ex;
            reported.Set();
        });

        Assert.True(reported.Wait(TimeSpan.FromSeconds(5)));
        Assert.IsType<InvalidOperationException>(caught);
        Assert.Equal("late", caught!.Message);
    }

    [Fact]
    public void FireAndForget_ReportsSynchronousError()
    {
        Exception? caught = null;

        TaskPitfalls.FireAndForget(() => throw new InvalidOperationException("now"), ex => caught = ex);

        SpinWait.SpinUntil(() => caught is not null, TimeSpan.FromSeconds(5));
        Assert.Equal("now", caught?.Message);
    }

    [Fact]
    public void RunSync_ReturnsResult() =>
        Assert.Equal(42, TaskPitfalls.RunSync(async () =>
        {
            await Task.Delay(10);
            return 42;
        }));

    [Fact]
    public void RunSync_ThrowsOriginalException_NotAggregate()
    {
        var ex = Record.Exception(() => TaskPitfalls.RunSync<int>(async () =>
        {
            await Task.Delay(10);
            throw new InvalidOperationException("boom");
        }));

        Assert.IsType<InvalidOperationException>(ex);
    }
}
