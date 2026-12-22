namespace Tasks.Task38_Iterators.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 38. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Метод с yield return компилятор превращает в класс-конечный автомат.
// Вызов метода только создаёт этот объект; тело начинает выполняться при
// первом MoveNext и останавливается на каждом yield return.
//
// Поэтому проверка аргументов внутри итератора сработает лишь при первом
// переборе. Решение: обычный метод проверяет и возвращает приватный итератор.
//
// Каждый foreach запрашивает новый энумератор, и итератор исполняется заново
// с начала (а побочные эффекты повторяются).
//
// Fibonacci() бесконечна, потребитель сам ограничивает её (Take, break).
// После 92-го числа long переполняется.
// ============================================================================

public static class Sequences
{
    public static IEnumerable<long> Fibonacci()
    {
        long a = 0, b = 1;
        while (true)
        {
            yield return a;
            (a, b) = (b, a + b);
        }
    }

    public static IEnumerable<T> EveryNth<T>(IEnumerable<T> source, int n)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfLessThan(n, 1);

        return Iterate(source, n);

        static IEnumerable<T> Iterate(IEnumerable<T> source, int n)
        {
            var position = 0;
            foreach (var item in source)
            {
                if (++position % n == 0) yield return item;
            }
        }
    }

    public static IEnumerable<T> MyWhere<T>(IEnumerable<T> source, Func<T, bool> predicate)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(predicate);

        return Iterate(source, predicate);

        static IEnumerable<T> Iterate(IEnumerable<T> source, Func<T, bool> predicate)
        {
            foreach (var item in source)
            {
                if (predicate(item)) yield return item;
            }
        }
    }
}
