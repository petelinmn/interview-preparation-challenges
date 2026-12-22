namespace Tasks.Task33_Records;

// ============================================================================
// Задача 33: record — неизменяемый тип с равенством по значению
// ============================================================================
//
// Ознакомительная задача: positional record, with-выражения, Deconstruct,
// проверка в инициализаторе свойства, перегрузка оператора, ToString.
//
// Требования к Money(decimal Amount, string Currency):
//   1. Валюта обязательна: null, "" или пробелы -> ArgumentException.
//      Хранится в верхнем регистре без пробелов по краям: "usd" -> "USD".
//   2. Равенство по значению: new Money(5, "usd") == new Money(5, "USD").
//   3. operator + складывает суммы одной валюты; разные валюты ->
//      InvalidOperationException.
//   4. Money.Zero("EUR") — нулевая сумма в валюте.
//   5. ToString() -> "12.50 USD" (два знака после запятой, точка — всегда,
//      независимо от культуры системы).
//
// Подумай, прежде чем писать:
//   • Чем record отличается от class: что генерирует компилятор?
//   • Как переопределить свойство, созданное из параметра record, чтобы
//     проверить значение? (Подсказка: свойство с тем же именем и инициализатором.)
//   • Почему record "изменяют" через with, и что при этом происходит с оригиналом?
//   • Чем record struct отличается от record class?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task33_"
// ============================================================================

public sealed record Money(decimal Amount, string Currency)
{
    public static Money operator +(Money left, Money right) => throw new NotImplementedException();

    public static Money Zero(string currency) => throw new NotImplementedException();
}
