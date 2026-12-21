namespace Tasks.Task35_Tuples;

// ============================================================================
// Задача 35: кортежи, деконструкция, ref
// ============================================================================
//
// Ознакомительная задача: именованные элементы кортежа, возврат нескольких
// значений, деконструкция, обмен значений.
//
// Требования:
//   1. MinMax(numbers) -> (Min, Max). Пустая последовательность ->
//      InvalidOperationException.
//   2. DivRem(a, b) -> (Quotient, Remainder). Деление на ноль —
//      DivideByZeroException.
//   3. SplitName(fullName) -> (First, Last): первое и последнее слово.
//      "Ada Augusta King" -> ("Ada", "King"); одно слово -> (слово, "");
//      пустая строка или пробелы -> ("", "").
//   4. Stats(numbers) -> (Count, Average); для пустой последовательности (0, 0).
//   5. Swap(ref a, ref b) меняет значения местами. Обобщённый метод.
//
// Подумай, прежде чем писать:
//   • Чем ValueTuple отличается от Tuple и от анонимного типа?
//   • Что такое деконструкция: "var (min, max) = MinMax(...)"?
//   • Как поменять две переменные без временной третьей?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task35_"
// ============================================================================

public static class TupleWarmup
{
    public static (int Min, int Max) MinMax(IEnumerable<int> numbers) => throw new NotImplementedException();

    public static (int Quotient, int Remainder) DivRem(int a, int b) => throw new NotImplementedException();

    public static (string First, string Last) SplitName(string fullName) => throw new NotImplementedException();

    public static (int Count, double Average) Stats(IEnumerable<int> numbers) => throw new NotImplementedException();

    public static void Swap<T>(ref T a, ref T b) => throw new NotImplementedException();
}
