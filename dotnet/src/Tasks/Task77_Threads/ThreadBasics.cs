namespace Tasks.Task77_Threads;

// ============================================================================
// Задача 77: Потоки руками (Thread)
// ============================================================================
//
// Ознакомительная задача: класс Thread напрямую. Нужен редко, но вопросы
// «чем отличается фоновый поток от основного» и «что будет с исключением
// в потоке» задают часто.
//
// 1. RunWorkers(count, work)
//    Запускает count ОТДЕЛЬНЫХ потоков; поток i вызывает work(i). Ждёт все
//    (Join) и возвращает результаты в порядке индексов: result[i] = work(i).
//    count <= 0 -> ArgumentOutOfRangeException.
//    Каждый поток должен получить СВОЙ индекс (ловушка с захватом
//    переменной цикла).
//
// 2. StartBackground(name, action)
//    Запускает и возвращает уже запущенный поток: IsBackground = true,
//    Name = name. Фоновый поток не мешает завершению процесса.
//
// 3. RunCatching(action)
//    Выполняет action в НОВОМ потоке, ждёт завершения и возвращает
//    исключение, брошенное внутри (или null, если всё прошло гладко).
//    Исключение не должно «убить» процесс.
//
// Подумай, прежде чем писать:
//   • Что произойдёт с процессом при необработанном исключении в потоке?
//   • Чем фоновый поток отличается от основного (foreground)?
//   • В каких случаях Thread лучше Task.Run (подсказка: LongRunning, стек,
//      приоритет, STA)? Дорого ли создавать поток?
//   • Что такое Join и что случится, если забыть его вызвать?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task77_"
// ============================================================================

public static class ThreadBasics
{
    public static int[] RunWorkers(int count, Func<int, int> work) => throw new NotImplementedException();

    public static Thread StartBackground(string name, Action action) => throw new NotImplementedException();

    public static Exception? RunCatching(Action action) => throw new NotImplementedException();
}
