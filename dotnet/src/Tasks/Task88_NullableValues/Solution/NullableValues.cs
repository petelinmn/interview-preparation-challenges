using System.Globalization;

namespace Tasks.Task88_NullableValues.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 88. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// int? — это Nullable<int>: struct { bool HasValue; int Value }. Это
// значимый тип, поэтому int? НЕ ссылка и NullReferenceException не даст;
// зато у `.Value` при отсутствии значения будет InvalidOperationException,
// как и у явного приведения `(int)x`. Безопасные варианты:
// `x ?? 0`, `x.GetValueOrDefault()`, `x is int v`.
//
// «Поднятые» (lifted) операторы: арифметика и сравнения для T? определены
// так, что результат зависит от null:
//   • арифметика (+ - * /): если любой операнд null -> результат null;
//   • сравнения (< > <= >=): если любой операнд null -> false (!);
//   • равенство ==: null == null это true, null == 5 это false;
//     != обратно ему (а не «любое сравнение с null даёт false»).
// Следствие: `a < b` и `a >= b` могут обе оказаться false (когда есть null),
// поэтому !(a < b) НЕ равно (a >= b). Не «отрицай» сравнения с nullable.
//
// bool? и трёхзначная логика (как NULL в SQL, но не совсем):
//   true  | null == true      (достаточно одного true)
//   false | null == null
//   false & null == false     (достаточно одного false)
//   true  & null == null
// Операторы && и || для bool? НЕ определены, только & и |.
//
// Ответы на викторину: [true, false, false, true, true, true, false]
//  1. none == null       -> true.
//  2. none < 1           -> false (сравнение с null).
//  3. none >= other      -> false: для <, >, <=, >= «поднятые» операторы
//     возвращают false, если ХОТЯ БЫ ОДИН операнд null, даже когда оба null.
//  4. none == other      -> true (два null равны, ведь == устроен иначе).
//  5. none + 1 == null   -> true (арифметика с null даёт null).
//  6. (unknown | true) == true  -> true.
//  7. (unknown & true) == false -> false: результат null, а null == false это false.
// ============================================================================

public static class NullableValues
{
    public static int Sum(IEnumerable<int?> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var total = 0;
        foreach (var value in values)
            total += value ?? 0;

        return total;
    }

    public static int? Max(int? a, int? b)
    {
        if (a is null) return b;
        if (b is null) return a;

        return Math.Max(a.Value, b.Value);
    }

    public static int? ParseOrNull(string? text) =>
        int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : null;

    public static bool? AllTrue(IEnumerable<bool?> values)
    {
        ArgumentNullException.ThrowIfNull(values);

        var sawNull = false;
        foreach (var value in values)
        {
            if (value == false) return false;
            if (value is null) sawNull = true;
        }

        return sawNull ? null : true;
    }

    public static int CompareNullsFirst(int? a, int? b) => Nullable.Compare(a, b);
}

public static class LiftedQuiz
{
    public static bool[] Actual()
    {
        int? none = null;
        int? other = null;
        bool? unknown = null;

        return
        [
            none == null,
            none < 1,
            none >= other,
            none == other,
            none + 1 == null,
            (unknown | true) == true,
            (unknown & true) == false,
        ];
    }

    public static bool[] Expected() => [true, false, false, true, true, true, false];
}
