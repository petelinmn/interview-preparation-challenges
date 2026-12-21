namespace Tasks.Task81_Numbers;

// ============================================================================
// Задача 81: Числа: переполнение, деление, округление, сравнение
// ============================================================================
//
// Ознакомительная задача: пять мелочей, на которых спотыкаются в реальном
// коде и на собеседованиях.
//
// 1. Mod(a, b) — остаток от деления, который ВСЕГДА неотрицателен
//    (в C# -1 % 3 == -1). b <= 0 -> ArgumentOutOfRangeException.
//    Mod(-1, 3) == 2, Mod(7, 3) == 1, Mod(-6, 3) == 0.
//
// 2. DivideRoundUp(a, b) — деление с округлением ВВЕРХ для a >= 0, b > 0
//    без Math.Ceiling и double. DivideRoundUp(7, 2) == 4, (6, 2) == 3,
//    (0, 5) == 0. Нарушение условий -> ArgumentOutOfRangeException.
//    Не должно переполняться при a == int.MaxValue.
//
// 3. Average(a, b) — среднее двух int, округлённое ВНИЗ (к -inf), без
//    переполнения: Average(int.MaxValue, int.MaxValue) == int.MaxValue,
//    Average(-3, 0) == -2, Average(1, 2) == 1.
//
// 4. NearlyEqual(a, b, relTol = 1e-9, absTol = 1e-12) — сравнение double
//    «примерно». Равны, если |a - b| <= max(absTol, relTol * max(|a|, |b|)).
//    NaN не равен ничему (даже себе); одинаковые бесконечности равны.
//    0.1 + 0.2 и 0.3 должны считаться равными.
//
// 5. RoundMoney(x) — округление до 2 знаков «как в школе»: середина
//    уходит ОТ нуля (2.345 -> 2.35, -2.345 -> -2.35). Math.Round по
//    умолчанию делает иначе.
//
// 6. CheckedAdd(a, b) — сумма int; при переполнении OverflowException
//    (по умолчанию C# переполнение тихо «заворачивает» число).
//
// Подумай, прежде чем писать:
//   • Почему (a + b) / 2 ломается на больших числах?
//   • Почему 0.1 + 0.2 != 0.3 и можно ли сравнивать double через ==?
//   • Что такое «банковское округление» и зачем оно существует?
//   • Для чего decimal и почему он не подходит для научных расчётов?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task81_"
// ============================================================================

public static class NumberTraps
{
    public static int Mod(int a, int b) => throw new NotImplementedException();

    public static int DivideRoundUp(int a, int b) => throw new NotImplementedException();

    public static int Average(int a, int b) => throw new NotImplementedException();

    public static bool NearlyEqual(double a, double b, double relTol = 1e-9, double absTol = 1e-12) =>
        throw new NotImplementedException();

    public static decimal RoundMoney(decimal value) => throw new NotImplementedException();

    public static int CheckedAdd(int a, int b) => throw new NotImplementedException();
}
