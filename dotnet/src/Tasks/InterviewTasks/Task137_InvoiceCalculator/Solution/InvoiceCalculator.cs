namespace Tasks.InterviewTasks.Task137_InvoiceCalculator.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 137. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Правила округления определяет законодательство и учётная система.
//     Здесь выбрано: позиции — до копеек, НДС — по группе ставок.
//   • Скидка распределяется по позициям, а не вычитается из итога: так
//     НДС считается с правильной базы.
//
// Разбор.
//   • decimal хранит десятичные дроби точно (0.1m + 0.2m == 0.3m), double —
//     нет. Для денег только decimal.
//   • Math.Round по умолчанию округляет к чётному (банковское): 0.125 -> 0.12,
//     0.135 -> 0.14. Для счетов договариваются о явном режиме, здесь
//     AwayFromZero.
//   • НДС по группе. Три позиции по 0.25 со ставкой 10%: по позициям
//     НДС 0.025 -> 0.03 каждая, итого 0.09. По группе: 0.75 * 0.1 = 0.075
//     -> 0.08. Разница в копейку — повод для спора с бухгалтерией,
//     поэтому правило должно быть зафиксировано.
//
// Что обычно спрашивают дальше:
//   • Как распределить остаток копеек при скидке (метод наибольшего остатка)?
//   • Как хранить деньги в БД (numeric(18,2)) и в JSON?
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
        ArgumentNullException.ThrowIfNull(lines);
        if (lines.Count == 0)
            throw new ArgumentException("Нужна хотя бы одна позиция", nameof(lines));
        ArgumentOutOfRangeException.ThrowIfLessThan(discountPercent, 0m);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(discountPercent, 100m);

        foreach (var line in lines)
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(line.Quantity, 1);
            ArgumentOutOfRangeException.ThrowIfLessThan(line.UnitPrice, 0m);
            ArgumentOutOfRangeException.ThrowIfLessThan(line.VatRate, 0m);
            ArgumentOutOfRangeException.ThrowIfGreaterThan(line.VatRate, 1m);
        }

        var factor = 1m - discountPercent / 100m;
        var priced = lines
            .Select(l =>
            {
                var gross = Round(l.Quantity * l.UnitPrice);
                return (Line: l, Before: gross, After: Round(gross * factor));
            })
            .ToList();

        var net = priced.Sum(p => p.After);
        var vat = priced
            .GroupBy(p => p.Line.VatRate)
            .Sum(g => Round(g.Sum(p => p.After) * g.Key));

        return new Invoice(
            priced.Select(p => new InvoiceLineTotal(p.Line.Description, p.After)).ToList(),
            net,
            vat,
            net + vat,
            priced.Sum(p => p.Before) - net);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}
