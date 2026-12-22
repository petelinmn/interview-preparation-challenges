namespace Tasks.Task40_Exceptions;

// ============================================================================
// Задача 40: исключения — try/catch/finally, фильтры, своё исключение
// ============================================================================
//
// Ознакомительная задача: когда бросать и ловить исключения, InnerException,
// "throw;" против "throw ex;", exception filters, finally.
//
// Требования:
//   1. AgeParser.Parse(text) возвращает возраст 0..150.
//        null / пусто / пробелы            -> ValidationException("Age is required")
//        не целое число или слишком большое -> ValidationException("Age must be a number"),
//                                              InnerException — исходное исключение
//        вне диапазона 0..150               -> ValidationException("Age must be between 0 and 150")
//      Пробелы по краям допустимы: " 42 " -> 42. Культура не влияет.
//   2. AgeParser.TryParse(text, out age, out error) — то же без исключений:
//      true и error == null при успехе; false, age == 0 и error с тем же
//      сообщением при неудаче.
//   3. AgeParser.RunWithCleanup(action, cleanup) — выполняет action; cleanup
//      выполняется ВСЕГДА (и при успехе, и при исключении). Исключение action
//      летит наружу тем же объектом, не обёрнутым.
//
// Класс ValidationException уже объявлен.
//
// Подумай, прежде чем писать:
//   • Чем "throw;" отличается от "throw ex;"? Что происходит со стеком?
//   • Зачем передавать inner exception в конструктор?
//   • Почему исключения — не способ управления потоком, и что тогда TryParse?
//   • Что делает "catch (X e) when (...)" и когда он лучше if внутри catch?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task40_"
// ============================================================================

public sealed class ValidationException : Exception
{
    public ValidationException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}

public static class AgeParser
{
    public static int Parse(string? text) => throw new NotImplementedException();

    public static bool TryParse(string? text, out int age, out string? error) =>
        throw new NotImplementedException();

    public static void RunWithCleanup(Action action, Action cleanup) => throw new NotImplementedException();
}
