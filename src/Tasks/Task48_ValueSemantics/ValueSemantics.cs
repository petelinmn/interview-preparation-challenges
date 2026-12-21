namespace Tasks.Task48_ValueSemantics;

// ============================================================================
// Задача 48: значимые и ссылочные типы, ref / out / in
// ============================================================================
//
// Ознакомительная задача: передача параметров по значению и по ссылке,
// out-параметры и паттерн Try, структуры как значения.
//
// Требования (ValueSemantics):
//   1. Increment(ref value) увеличивает переданную переменную на 1.
//   2. Swap(ref a, ref b) меняет значения двух переменных.
//   3. DivRem(a, b, out remainder) возвращает частное, остаток кладёт в
//      remainder. Деление на 0 -> DivideByZeroException.
//   4. TryParsePositive(text, out value): true и value > 0, если строка —
//      целое число > 0 (пробелы по краям допустимы, культура не влияет);
//      иначе false и value == 0.
//   5. ResetToOrigin(ref point) — записывает в переменную точку (0, 0).
//
// Тип Point2D (readonly record struct) уже объявлен; нужно реализовать:
//   • Moved(dx, dy) — НОВАЯ точка, исходная не меняется;
//   • DistanceTo(other) — евклидово расстояние.
//
// Подумай, прежде чем писать:
//   • Что происходит при передаче int в метод "по значению"? А объекта класса?
//   • Чем ref отличается от out и от in? Когда нужен in?
//   • Почему "void Move(Point p) { p.X += 1; }" ничего не меняет у struct,
//     но меняет у class?
//   • Что такое упаковка (boxing) и когда она случается?
//   • Как сравниваются структуры по умолчанию, а как — record struct?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task48_"
// ============================================================================

public readonly record struct Point2D(double X, double Y)
{
    public Point2D Moved(double dx, double dy) => throw new NotImplementedException();

    public double DistanceTo(Point2D other) => throw new NotImplementedException();
}

public static class ValueSemantics
{
    public static void Increment(ref int value) => throw new NotImplementedException();

    public static void Swap(ref int a, ref int b) => throw new NotImplementedException();

    public static int DivRem(int a, int b, out int remainder) => throw new NotImplementedException();

    public static bool TryParsePositive(string? text, out int value) => throw new NotImplementedException();

    public static void ResetToOrigin(ref Point2D point) => throw new NotImplementedException();
}
