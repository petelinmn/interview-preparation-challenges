namespace Tasks.Task49_ParamsAndLocals;

// ============================================================================
// Задача 49: params, необязательные параметры, локальные функции, checked
// ============================================================================
//
// Ознакомительная задача: удобство сигнатур и мелкие возможности языка.
//
// Требования (LanguageTricks):
//   1. Sum(params int[] numbers) -> long: сумма любого числа аргументов
//      (Sum() == 0, Sum(1, 2, 3) == 6, можно передать и готовый массив).
//   2. Join(separator = ", ", params string[] parts) — склеивает parts через
//      separator. Join() == "", Join(", ", "a", "b") == "a, b".
//   3. Factorial(n) -> long: n! для n >= 0. n < 0 -> ArgumentOutOfRangeException.
//      При переполнении long (n > 20) — OverflowException, а не молча неверное
//      число. Реализовать рекурсией через ЛОКАЛЬНУЮ функцию.
//   4. PrimesUpTo(n) — все простые числа от 2 до n включительно (n < 2 ->
//      пустой список). Проверку "простое ли" вынеси в локальную функцию.
//
// Подумай, прежде чем писать:
//   • Что именно создаёт компилятор для params? Как избежать лишней аллокации?
//   • Что произойдёт при вызове Join("-")? А Join("-", "a")? Что здесь parts?
//   • Чем checked отличается от unchecked и что по умолчанию в .NET?
//   • Зачем локальная функция, если можно приватный метод? Что значит static
//     у локальной функции?
//   • Чем именованные аргументы Join(parts: new[] { "x" }) полезны?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task49_"
// ============================================================================

public static class LanguageTricks
{
    public static long Sum(params int[] numbers) => throw new NotImplementedException();

    public static string Join(string separator = ", ", params string[] parts) => throw new NotImplementedException();

    public static long Factorial(int n) => throw new NotImplementedException();

    public static IReadOnlyList<int> PrimesUpTo(int n) => throw new NotImplementedException();
}
