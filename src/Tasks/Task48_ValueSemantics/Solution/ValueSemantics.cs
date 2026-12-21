using System.Globalization;

namespace Tasks.Task48_ValueSemantics.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 48. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// По умолчанию аргумент передаётся ПО ЗНАЧЕНИЮ: метод получает копию. Для int
// это копия числа; для объекта класса — копия ССЫЛКИ, поэтому метод может
// изменить сам объект, но не подменить его у вызывающего.
//
// ref — передать саму переменную: метод читает и пишет оригинал.
// out — то же, но метод ОБЯЗАН присвоить значение до выхода; вызывающему
//       инициализировать переменную заранее не нужно (паттерн TryParse).
// in  — передать по ссылке только для чтения: без копирования большой
//       структуры.
//
// Структура — значимый тип: "p.X += 1" внутри метода меняет копию. Поэтому
// структуры лучше делать readonly и "менять" возвратом новой (Moved).
//
// Упаковка (boxing) — превращение значимого типа в object: структура копируется
// в кучу. Происходит при приведении к object/интерфейсу и в старых
// необобщённых коллекциях.
//
// Структуры по умолчанию сравниваются по полям через рефлексию-подобный
// медленный путь (ValueType.Equals); record struct генерирует быстрые Equals,
// ==, GetHashCode и ToString.
// ============================================================================

public readonly record struct Point2D(double X, double Y)
{
    public Point2D Moved(double dx, double dy) => new(X + dx, Y + dy);

    public double DistanceTo(Point2D other)
    {
        var dx = other.X - X;
        var dy = other.Y - Y;
        return Math.Sqrt(dx * dx + dy * dy);
    }
}

public static class ValueSemantics
{
    public static void Increment(ref int value) => value++;

    public static void Swap(ref int a, ref int b) => (a, b) = (b, a);

    public static int DivRem(int a, int b, out int remainder)
    {
        var quotient = a / b; // бросит DivideByZeroException до присвоения out
        remainder = a % b;
        return quotient;
    }

    public static bool TryParsePositive(string? text, out int value)
    {
        if (int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsed) && parsed > 0)
        {
            value = parsed;
            return true;
        }

        value = 0;
        return false;
    }

    public static void ResetToOrigin(ref Point2D point) => point = default;
}
