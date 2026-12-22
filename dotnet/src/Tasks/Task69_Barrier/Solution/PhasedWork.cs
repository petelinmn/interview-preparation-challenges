using System.Collections.Concurrent;

namespace Tasks.Task69_Barrier.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 69. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Barrier(n) — точка встречи для n участников. SignalAndWait() блокирует
// поток, пока не придут все n; тогда барьер «срабатывает» и все идут дальше.
// Перед этим ровно один из потоков выполняет post-phase действие, пока
// остальные ещё ждут: удобно для «подвести итоги фазы».
//
// Почему выделенные потоки (Thread), а не Task.Run: каждый участник БЛОКИРУЕТ
// поток в SignalAndWait. Если участников больше, чем потоков в пуле,
// часть из них даже не стартует, барьер никогда не соберёт всех, и мы
// получаем взаимную блокировку. Для барьеров, как и для блокирующих очередей,
// надёжнее отдельный поток на участника (или LongRunning).
//
// Если участник упал и просто вышел, остальные будут ждать его вечно.
// Поэтому при исключении вызываем RemoveParticipant: барьер теперь ждёт на
// одного участника меньше. Это важно делать до выхода из потока.
//
// Номер фазы в post-phase действии считаем сами: действие выполняется строго
// по одному потоку за раз и строго по порядку, так что обычного счётчика
// достаточно, никакой синхронизации не требуется.
// ============================================================================

public static class PhasedWork
{
    public static void Run(int workers, int phases, Action<int, int> step, Action<int>? onPhaseCompleted = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(workers);
        ArgumentOutOfRangeException.ThrowIfNegative(phases);
        ArgumentNullException.ThrowIfNull(step);

        var completedPhases = 0;
        var errors = new ConcurrentQueue<Exception>();

        using var barrier = new Barrier(workers, _ => onPhaseCompleted?.Invoke(completedPhases++));

        var threads = new Thread[workers];
        for (var w = 0; w < workers; w++)
        {
            var worker = w; // копия: каждый поток должен видеть СВОЙ номер
            threads[w] = new Thread(() =>
            {
                try
                {
                    for (var phase = 0; phase < phases; phase++)
                    {
                        step(worker, phase);
                        barrier.SignalAndWait();
                    }
                }
                catch (Exception ex)
                {
                    errors.Enqueue(ex);
                    barrier.RemoveParticipant();
                }
            });
            threads[w].Start();
        }

        foreach (var thread in threads)
            thread.Join();

        if (!errors.IsEmpty)
            throw new AggregateException(errors);
    }
}
