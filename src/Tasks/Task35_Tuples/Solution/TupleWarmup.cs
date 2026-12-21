namespace Tasks.Task35_Tuples.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 35. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// (int Min, int Max) — это System.ValueTuple<int, int>: структура, а не класс,
// поэтому без аллокации в куче; имена Min/Max существуют только на этапе
// компиляции. System.Tuple — старый ссылочный тип, Item1/Item2 без имён.
// Анонимный тип нельзя вернуть из метода с понятной сигнатурой.
//
// Деконструкция "var (min, max) = ..." раскладывает кортеж по переменным.
//
// "(a, b) = (b, a)" — обмен без третьей переменной: правая часть целиком
// вычисляется до присваивания.
// ============================================================================

public static class TupleWarmup
{
    public static (int Min, int Max) MinMax(IEnumerable<int> numbers)
    {
        using var enumerator = numbers.GetEnumerator();
        if (!enumerator.MoveNext()) throw new InvalidOperationException("Sequence is empty.");

        var min = enumerator.Current;
        var max = min;
        while (enumerator.MoveNext())
        {
            min = Math.Min(min, enumerator.Current);
            max = Math.Max(max, enumerator.Current);
        }

        return (min, max);
    }

    public static (int Quotient, int Remainder) DivRem(int a, int b) => (a / b, a % b);

    public static (string First, string Last) SplitName(string fullName)
    {
        var words = fullName.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        return words.Length switch
        {
            0 => ("", ""),
            1 => (words[0], ""),
            _ => (words[0], words[^1]),
        };
    }

    public static (int Count, double Average) Stats(IEnumerable<int> numbers)
    {
        var list = numbers.ToList();
        return list.Count == 0 ? (0, 0) : (list.Count, list.Average());
    }

    public static void Swap<T>(ref T a, ref T b) => (a, b) = (b, a);
}
