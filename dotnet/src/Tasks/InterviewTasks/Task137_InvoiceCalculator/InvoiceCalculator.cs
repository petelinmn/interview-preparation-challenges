namespace Tasks.InterviewTasks.Task137_InvoiceCalculator;

// ============================================================================
// Задача 137: расчёт счёта с НДС и скидкой
// ============================================================================
//
// Контекст. Нужно посчитать счёт: позиции с разными ставками НДС и общая
// скидка в процентах. Все суммы — decimal, округление до копеек (2 знака)
// «от нуля» (MidpointRounding.AwayFromZero): 0.125 -> 0.13.
//
// Требования:
//   1. Сумма позиции без НДС: Quantity * UnitPrice, округлённая до 2 знаков.
//   2. Скидка discountPercent (0..100) применяется к каждой позиции:
//      сумма после скидки = round(сумма * (1 - discountPercent / 100), 2).
//   3. Net — сумма позиций после скидки. Discount — общая скидка:
//      сумма позиций до скидки минус Net.
//   4. НДС считается по группам ставок, а не по каждой позиции:
//      для каждой ставки VatRate складываем суммы позиций после скидки,
//      НДС группы = round(сумма * ставка, 2). Vat — сумма по группам.
//   5. Gross = Net + Vat.
//   6. Lines в результате — в том же порядке, что на входе: описание и
//      сумма после скидки.
//   7. lines == null -> ArgumentNullException. Пустой список ->
//      ArgumentException. Quantity < 1, UnitPrice < 0, VatRate вне 0..1,
//      discountPercent вне 0..100 -> ArgumentOutOfRangeException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Цены с НДС или без? Скидка на
//     позицию или на счёт? Как закон требует округлять?)
//   • Почему округление НДС «по каждой позиции» и «по группе» даёт разные
//     итоги? Какая сумма сойдётся с бухгалтерией?
//   • Почему double здесь не годится? Что такое банковское округление
//     и чем оно отличается от «от нуля»?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task137_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Math.Round(x, 2, MidpointRounding.AwayFromZero).
//   2. GroupBy(line => line.VatRate) и сумма внутри группы.
// ============================================================================

public sealed record InvoiceLine(string Description, int Quantity, decimal UnitPrice, decimal VatRate);

public sealed record InvoiceLineTotal(string Description, decimal Net);

public sealed record Invoice(
    IReadOnlyList<InvoiceLineTotal> Lines,
    decimal Net,
    decimal Vat,
    decimal Gross,
    decimal Discount);

public static class InvoiceCalculator
{
    public static Invoice Calculate(IReadOnlyCollection<InvoiceLine> lines, decimal discountPercent = 0m)
    {
        throw new NotImplementedException();
    }
}
