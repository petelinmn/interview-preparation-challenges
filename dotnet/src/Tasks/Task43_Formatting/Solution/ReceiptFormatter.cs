using System.Globalization;
using System.Text;

namespace Tasks.Task43_Formatting.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 43. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Обычная интерполяция форматирует числа в ТЕКУЩЕЙ культуре потока: на
// русской машине 1.5 станет "1,5", и такой чек, записанный в файл или
// отправленный по сети, сломает любой разбор. Для машинного формата всегда
// указывают InvariantCulture. Для текста, который читает пользователь, —
// его культуру.
//
// Интерполяция и string.Format дают один и тот же результат; интерполяция
// компилируется в DefaultInterpolatedStringHandler и обычно не медленнее.
//
// "{x,8}" выравнивает по правому краю на 8 символов, "{x,-10}" — по левому.
// Если значение длиннее ширины, оно не обрезается.
//
// "F2" — фиксированные два знака; для decimal это точное округление без
// перехода через double. (Округление "банковское"/от нуля — отдельный вопрос:
// для денег явно используют Math.Round(x, 2, MidpointRounding...).)
//
// Склейка строк в цикле через "+=" создаёт новую строку каждый раз, поэтому
// здесь StringBuilder.
// ============================================================================

public sealed record ReceiptItem(string Name, int Quantity, decimal UnitPrice);

public static class ReceiptFormatter
{
    public static string Format(IReadOnlyList<ReceiptItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var culture = CultureInfo.InvariantCulture;
        var builder = new StringBuilder();
        var total = 0m;

        foreach (var item in items)
        {
            var lineTotal = item.Quantity * item.UnitPrice;
            total += lineTotal;
            builder.Append(string.Create(
                culture,
                $"{item.Name,-10} {item.Quantity,3} x {item.UnitPrice,7:F2} = {lineTotal,8:F2}"));
            builder.Append('\n');
        }

        const string label = "TOTAL";
        builder.Append(string.Create(culture, $"{label,-10}{total,25:F2}"));
        return builder.ToString();
    }
}
