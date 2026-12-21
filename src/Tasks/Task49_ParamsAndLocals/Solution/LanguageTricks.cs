namespace Tasks.Task49_ParamsAndLocals.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 49. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// params int[] — компилятор собирает переданные аргументы в новый массив при
// каждом вызове (аллокация). Начиная с C# 13 можно писать
// "params ReadOnlySpan<int>": массив тогда не нужен.
//
// Join("-") — первый аргумент всегда попадает в separator, parts будет пустым
// массивом. Join("-", "a") — separator = "-", parts = ["a"], результат "a".
// Именованные аргументы убирают неоднозначность: Join(parts: ["x", "y"]).
//
// По умолчанию арифметика в .NET unchecked: int.MaxValue + 1 молча становится
// отрицательным числом. checked(...) превращает переполнение в OverflowException.
// Для всего проекта это включает флаг <CheckForOverflowUnderflow>.
//
// Локальная функция видна только внутри метода и может использовать
// переменные метода. static-локальная функция запрещает захват, поэтому не
// создаёт замыкание (нет скрытого объекта в куче).
//
// 20! = 2 432 902 008 176 640 000 помещается в long, 21! — уже нет.
// ============================================================================

public static class LanguageTricks
{
    public static long Sum(params int[] numbers)
    {
        long total = 0;
        foreach (var number in numbers)
            total += number;
        return total;
    }

    public static string Join(string separator = ", ", params string[] parts) =>
        string.Join(separator, parts);

    public static long Factorial(int n)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(n);
        return Multiply(n);

        static long Multiply(int k) => k <= 1 ? 1 : checked(k * Multiply(k - 1));
    }

    public static IReadOnlyList<int> PrimesUpTo(int n)
    {
        var primes = new List<int>();
        for (var candidate = 2; candidate <= n; candidate++)
        {
            if (IsPrime(candidate)) primes.Add(candidate);
        }

        return primes;

        static bool IsPrime(int value)
        {
            for (var divisor = 2; (long)divisor * divisor <= value; divisor++)
            {
                if (value % divisor == 0) return false;
            }

            return true;
        }
    }
}
