using System.Globalization;

namespace Tasks.Task40_Exceptions.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 40. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// "throw;" перебрасывает текущее исключение и сохраняет исходный стек.
// "throw ex;" начинает стек заново с этой строки — место настоящей ошибки
// теряется. Когда нужно только выполнить код при ошибке — finally (он
// выполнится и при успехе), а не catch + throw.
//
// inner exception сохраняет причину: наверху видно и "Age must be a number",
// и исходный FormatException.
//
// Исключения дороги (стек, раскрутка) и предназначены для исключительных
// ситуаций. Для ожидаемых "неправильный ввод" есть Try-паттерн: bool + out.
//
// Фильтр "catch (E e) when (cond)" проверяется до раскрутки стека: если
// условие ложно, исключение продолжает лететь, как будто catch не было.
// ============================================================================

public sealed class ValidationException : Exception
{
    public ValidationException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}

public static class AgeParser
{
    public static int Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ValidationException("Age is required");

        int age;
        try
        {
            age = int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            throw new ValidationException("Age must be a number", e);
        }

        if (age is < 0 or > 150)
            throw new ValidationException("Age must be between 0 and 150");

        return age;
    }

    public static bool TryParse(string? text, out int age, out string? error)
    {
        try
        {
            age = Parse(text);
            error = null;
            return true;
        }
        catch (ValidationException e)
        {
            age = 0;
            error = e.Message;
            return false;
        }
    }

    public static void RunWithCleanup(Action action, Action cleanup)
    {
        ArgumentNullException.ThrowIfNull(action);
        ArgumentNullException.ThrowIfNull(cleanup);

        try
        {
            action();
        }
        finally
        {
            cleanup();
        }
    }
}
