using System.Collections.Concurrent;
using Tasks.Task69_Barrier;

namespace Tasks.Tests;

public class Task69_PhasedWorkTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, -1)]
    public void InvalidArguments_Throw(int workers, int phases) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => PhasedWork.Run(workers, phases, (_, _) => { }));

    [Fact]
    public void EveryWorkerRunsEveryPhase()
    {
        var seen = new ConcurrentBag<(int Worker, int Phase)>();

        PhasedWork.Run(4, 3, (w, p) => seen.Add((w, p)));

        Assert.Equal(12, seen.Count);
        Assert.Equal(12, seen.Distinct().Count());
    }

    [Fact]
    public void NobodyStartsNextPhaseBeforeEveryoneFinishedThePrevious()
    {
        var stamp = 0;
        var steps = new ConcurrentBag<(int Phase, int Stamp)>();
        var completions = new ConcurrentBag<(int Phase, int Stamp)>();

        PhasedWork.Run(4, 4,
            (worker, phase) =>
            {
                Thread.Sleep(worker * 15); // разная скорость потоков
                steps.Add((phase, Interlocked.Increment(ref stamp)));
            },
            phase => completions.Add((phase, Interlocked.Increment(ref stamp))));

        for (var p = 0; p < 3; p++)
        {
            var lastOfPhase = steps.Where(s => s.Phase == p).Max(s => s.Stamp);
            var firstOfNext = steps.Where(s => s.Phase == p + 1).Min(s => s.Stamp);
            Assert.True(lastOfPhase < firstOfNext, $"фаза {p + 1} началась до конца фазы {p}");
        }

        // post-phase: ровно по разу на фазу, между фазами
        Assert.Equal([0, 1, 2, 3], completions.OrderBy(c => c.Stamp).Select(c => c.Phase));
        foreach (var (phase, completionStamp) in completions)
        {
            Assert.True(completionStamp > steps.Where(s => s.Phase == phase).Max(s => s.Stamp));
            if (phase < 3)
                Assert.True(completionStamp < steps.Where(s => s.Phase == phase + 1).Min(s => s.Stamp));
        }
    }

    [Fact]
    public void ZeroPhases_DoesNothing()
    {
        var called = false;

        PhasedWork.Run(3, 0, (_, _) => called = true, _ => called = true);

        Assert.False(called);
    }

    [Fact]
    public void FailingWorker_DoesNotHangOthers_AndErrorIsReported()
    {
        var finishedSteps = 0;

        var run = Task.Run(() => PhasedWork.Run(3, 3, (worker, phase) =>
        {
            if (worker == 1 && phase == 1) throw new InvalidOperationException("boom");
            Interlocked.Increment(ref finishedSteps);
        }));

        var ex = Assert.Throws<AggregateException>(() => run.Wait(TimeSpan.FromSeconds(10)));
        var inner = Assert.IsType<AggregateException>(ex.InnerException);
        Assert.IsType<InvalidOperationException>(Assert.Single(inner.InnerExceptions));
        // воркеры 0 и 2 прошли все 3 фазы, воркер 1 — только фазу 0
        Assert.Equal(7, finishedSteps);
    }
}
