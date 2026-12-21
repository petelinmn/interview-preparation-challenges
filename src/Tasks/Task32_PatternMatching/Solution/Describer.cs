using System.Collections;

namespace Tasks.Task32_PatternMatching.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 32. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Ветки switch-выражения проверяются сверху вниз, срабатывает первая
// подошедшая. Поэтому "int n when n < 0" стоит раньше "0", а "string" раньше
// "ICollection" (строка — не ICollection, но порядок "частное -> общее"
// правильная привычка).
//
// Если ни одна ветка не подошла, будет SwitchExpressionException. Компилятор
// предупреждает, когда видит, что шаблоны неполны, и "_" закрывает остаток.
//
// "is not null" нельзя перегрузить оператором, а "!= null" можно: для
// пользовательского типа с operator != результат может удивить.
//
// В кортежном шаблоне ("US" or "CA", <= 1.0) используются сразу шаблон
// "or" для строк и relational-шаблон для числа.
// ============================================================================

public static class Describer
{
    public static string Describe(object? value) => value switch
    {
        null => "nothing",
        int n when n < 0 => "negative number",
        0 => "zero",
        int => "positive number",
        string { Length: 0 } => "empty string",
        string s => $"string of length {s.Length}",
        bool b => b ? "yes" : "no",
        ICollection { Count: 0 } => "empty collection",
        ICollection c => $"collection of {c.Count}",
        _ => value.GetType().Name,
    };

    public static decimal ShippingCost(double weightKg, string country)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(weightKg);
        ArgumentNullException.ThrowIfNull(country);

        return (country, weightKg) switch
        {
            ("US" or "CA", <= 1.0) => 5m,
            ("US" or "CA", <= 5.0) => 10m,
            ("US" or "CA", _) => 20m,
            ("DE" or "FR", <= 1.0) => 7m,
            ("DE" or "FR", <= 5.0) => 14m,
            ("DE" or "FR", _) => 28m,
            _ => 30m,
        };
    }

    public static string FizzBuzz(int n)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(n, 1);

        return (n % 3, n % 5) switch
        {
            (0, 0) => "FizzBuzz",
            (0, _) => "Fizz",
            (_, 0) => "Buzz",
            _ => n.ToString(),
        };
    }
}
