using System.Numerics;

namespace Tasks.Task80_Boxing.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 80. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Упаковка (boxing) — копирование значимого типа в кучу как object. Каждое
// `object o = 5;` создаёт новый объект (аллокация + нагрузка на GC).
// Распаковка (unboxing) — обратное приведение, и ТОЛЬКО к точно такому же
// типу: `(long)(object)5` бросит InvalidCastException, так как внутри лежит
// именно int. Верно: `(long)(int)o`.
//
// Где упаковка возникает неявно: приведение struct к интерфейсу или object,
// передача struct в параметр object (string.Format, params object[]),
// старые коллекции ArrayList/Hashtable, вызов виртуальных методов object
// (Equals, GetHashCode, ToString) у struct без своего переопределения.
//
// Обобщённая арифметика (.NET 7+): INumber<T> и другие «generic math»
// интерфейсы позволяют писать `T.Zero`, `a + b` для любого числового типа.
// JIT создаёт отдельную специализацию для каждого значимого T: упаковки нет,
// скорость как у ручного кода для int.
//
// ---- Ответы на викторину ----
//  1. ReferenceEquals(five, otherFive) == false: две отдельные упаковки,
//     это два разных объекта в куче.
//  2. five.Equals(otherFive) == true: Int32.Equals(object) сравнивает типы и
//     значения.
//  3. five.Equals(fiveLong) == false: Int32.Equals(object) принимает только
//     упакованный Int32; тип другой (Int64), значит false, хотя 5 == 5L.
//  4. five == otherFive == false: оба операнда статически object, и ==
//     сравнивает ссылки, а не значения (компилятор предупреждает об этом).
//  5. 5 == 5L == true: int неявно расширяется до long, числа равны.
//  6. five is int == true.
//  7. true: распаковка в long из упакованного int невозможна.
// ============================================================================

public static class NumericSum
{
    public static double SumBoxed(IEnumerable<object?> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var total = 0.0;
        foreach (var value in values)
        {
            total += value switch
            {
                sbyte v => v,
                byte v => v,
                short v => v,
                ushort v => v,
                int v => v,
                uint v => v,
                long v => v,
                ulong v => v,
                float v => v,
                double v => v,
                decimal v => (double)v,
                null => throw new ArgumentException("Значение null не является числом."),
                _ => throw new ArgumentException($"Тип {value.GetType().Name} не является числом."),
            };
        }

        return total;
    }

    public static T Sum<T>(IEnumerable<T> values) where T : INumber<T>
    {
        ArgumentNullException.ThrowIfNull(values);

        var total = T.Zero;
        foreach (var value in values)
            total += value;

        return total;
    }
}

public static class BoxingQuiz
{
    public static bool[] Actual()
    {
        object five = 5;
        object otherFive = 5;
        object fiveLong = 5L;

        bool unboxToLongFails;
        try
        {
            _ = (long)five;
            unboxToLongFails = false;
        }
        catch (InvalidCastException)
        {
            unboxToLongFails = true;
        }

        return
        [
            ReferenceEquals(five, otherFive),
            five.Equals(otherFive),
            five.Equals(fiveLong),
            five == otherFive,
            5 == 5L,
            five is int,
            unboxToLongFails,
        ];
    }

    public static bool[] Expected() => [false, true, false, false, true, true, true];
}
