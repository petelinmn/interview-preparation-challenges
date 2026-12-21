namespace Tasks.Task81_Numbers.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 81. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// 1. Оператор % в C# возвращает остаток со знаком ДЕЛИМОГО: -1 % 3 == -1.
//    Для «математического» остатка: ((a % b) + b) % b. Это важно для
//    индексов кольцевых буферов и хеш-корзин (индекс не должен быть < 0).
//
// 2. Ceil(a / b) для целых: (a + b - 1) / b, но при a около int.MaxValue
//    сумма переполняется. Безопасная форма: a / b + (a % b != 0 ? 1 : 0).
//
// 3. (a + b) / 2 переполняется, если сумма не помещается в int. Решение:
//    считать в long и сдвигом вправо округлять к -inf: `>> 1` — это
//    арифметический сдвиг, то есть floor-деление на 2 (в отличие от `/ 2`,
//    которое округляет к нулю: -3 / 2 == -1, а -3 >> 1 == -2).
//
// 4. double — двоичная дробь, 0.1 и 0.2 точно представить нельзя, поэтому
//    0.1 + 0.2 == 0.30000000000000004. Сравнивать через == нельзя: берут
//    допуск. Абсолютный допуск плох для больших чисел, относительный — для чисел
//    около нуля, поэтому берут максимум из двух. NaN != NaN по стандарту
//    IEEE-754 (поэтому `x != x` — старый трюк проверки на NaN). Бесконечности
//    сравниваем отдельно, иначе inf - inf даст NaN.
//
// 5. Math.Round по умолчанию — «банковское» округление: середина уходит к
//    ближайшему ЧЁТНОМУ (2.5 -> 2, 3.5 -> 4). Оно статистически честнее,
//    не накапливает смещение при сложении многих значений. Для денег
//    по правилам «как в школе» нужен MidpointRounding.AwayFromZero.
//    И используем decimal: он хранит десятичные дроби точно (0.1m + 0.2m == 0.3m).
//
// 6. По умолчанию арифметика int НЕ проверяет переполнение (unchecked):
//    int.MaxValue + 1 == int.MinValue. Блок/оператор `checked` включает
//    проверку и бросает OverflowException. Проверку можно включить для
//    всего проекта флагом <CheckForOverflowUnderflow>.
// ============================================================================

public static class NumberTraps
{
    public static int Mod(int a, int b)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(b);

        var remainder = a % b;
        return remainder < 0 ? remainder + b : remainder;
    }

    public static int DivideRoundUp(int a, int b)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(a);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(b);

        return a / b + (a % b != 0 ? 1 : 0);
    }

    public static int Average(int a, int b) => (int)(((long)a + b) >> 1);

    public static bool NearlyEqual(double a, double b, double relTol = 1e-9, double absTol = 1e-12)
    {
        if (double.IsNaN(a) || double.IsNaN(b)) return false;
        if (double.IsInfinity(a) || double.IsInfinity(b)) return a == b;

        var diff = Math.Abs(a - b);
        var scale = Math.Max(Math.Abs(a), Math.Abs(b));
        return diff <= Math.Max(absTol, relTol * scale);
    }

    public static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

    public static int CheckedAdd(int a, int b) => checked(a + b);
}
