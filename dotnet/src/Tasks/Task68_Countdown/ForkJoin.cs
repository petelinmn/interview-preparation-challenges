namespace Tasks.Task68_Countdown;

// ============================================================================
// Задача 68: Запустить всё и дождаться всех (CountdownEvent)
// ============================================================================
//
// Ознакомительная задача: CountdownEvent как «счётчик оставшихся работ»,
// сбор исключений из нескольких потоков.
//
// Требования:
//   1. RunAll(actions) запускает КАЖДОЕ действие параллельно (в пуле потоков)
//      и возвращается, когда завершились ВСЕ.
//   2. Если часть действий бросила исключения, остальные всё равно
//      выполняются до конца; после этого RunAll бросает AggregateException
//      со ВСЕМИ исключениями.
//   3. Пустой список — вернуться сразу.
//   4. TryRunAll(actions, timeout) — то же самое, но ждёт не дольше timeout:
//      true — все успели, false — время вышло (действия продолжают работать
//      в фоне, их результаты уже не важны).
//      Если все успели, но были исключения, бросает AggregateException.
//   5. actions == null или null внутри списка -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Где вызывать Signal, чтобы он сработал и при исключении?
//   • Что будет, если по таймауту вызвать Dispose у CountdownEvent, пока
//     фоновые действия ещё работают и позже вызовут Signal?
//   • Чем это отличается от Task.WhenAll и когда CountdownEvent всё же нужен?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task68_"
// ============================================================================

public static class ForkJoin
{
    public static void RunAll(IReadOnlyList<Action> actions) => throw new NotImplementedException();

    public static bool TryRunAll(IReadOnlyList<Action> actions, TimeSpan timeout) =>
        throw new NotImplementedException();
}
