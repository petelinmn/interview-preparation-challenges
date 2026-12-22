using System.Globalization;

namespace Tasks.Task33_Records.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 33. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Для record компилятор генерирует: свойства, конструктор, Equals/GetHashCode
// по всем полям, ==/!=, Deconstruct, ToString и копирующий конструктор для with.
// Поэтому record хорошо работает как ключ словаря и как значение в тестах.
//
// Если объявить свойство с тем же именем, что и параметр, компилятор не
// генерирует своё, а использует твоё. Инициализатор "= Currency..." видит
// параметр конструктора, поэтому там можно проверить и нормализовать значение.
// Равенство при этом сравнивает уже нормализованное свойство.
//
// "m with { Amount = 7 }" создаёт копию и меняет в ней поле; m остаётся прежним.
// Обойти проверку можно: with { Currency = "" } не пройдёт через конструктор
// (init-аксессор у нас без проверки). Для денег стоит валидировать в init.
//
// ToString в sealed record переопределять можно. CultureInfo.InvariantCulture
// нужна, иначе в ru-RU получится "12,50".
// ============================================================================

public sealed record Money(decimal Amount, string Currency)
{
    public string Currency { get; init; } = string.IsNullOrWhiteSpace(Currency)
        ? throw new ArgumentException("Currency is required.", nameof(Currency))
        : Currency.Trim().ToUpperInvariant();

    public static Money operator +(Money left, Money right)
    {
        ArgumentNullException.ThrowIfNull(left);
        ArgumentNullException.ThrowIfNull(right);

        if (left.Currency != right.Currency)
            throw new InvalidOperationException($"Cannot add {right.Currency} to {left.Currency}.");

        return left with { Amount = left.Amount + right.Amount };
    }

    public static Money Zero(string currency) => new(0m, currency);

    public override string ToString() =>
        $"{Amount.ToString("F2", CultureInfo.InvariantCulture)} {Currency}";
}
