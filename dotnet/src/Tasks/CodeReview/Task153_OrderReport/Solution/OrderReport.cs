using System.Globalization;
using System.Text;

namespace Tasks.CodeReview.Task153_OrderReport.Solution;

// Замечания к исходному коду:
//   1. RemoveAll меняет список вызывающего. Метод отчёта не должен иметь
//      побочных эффектов.
//   2. active — отложенный запрос: GroupBy, Sum и Count перечисляют источник
//      трижды. Для БД это три запроса, и данные между ними могут измениться.
//   3. Деление decimal на ноль на пустом списке -> DivideByZeroException.
//   4. {x:F2} берёт CurrentCulture: на ru-RU получится "1,50".
//   5. Нет второго ключа сортировки: порядок при равных суммах зависит от
//      порядка входных данных.

public sealed record Order(string Customer, decimal Amount, bool Cancelled = false);

public sealed class OrderReport
{
    public string Build(IEnumerable<Order> orders)
    {
        var active = orders.Where(o => !o.Cancelled).ToList();

        var totals = active
            .GroupBy(o => o.Customer)
            .Select(g => (Customer: g.Key, Total: g.Sum(o => o.Amount)))
            .OrderByDescending(x => x.Total)
            .ThenBy(x => x.Customer, StringComparer.Ordinal);

        var culture = CultureInfo.InvariantCulture;
        var result = new StringBuilder();
        foreach (var (customer, total) in totals)
            result.Append(culture, $"{customer};{total:F2}\n");

        var average = active.Count == 0 ? 0 : active.Average(o => o.Amount);
        result.Append(culture, $"Средний чек;{average:F2}");
        return result.ToString();
    }
}
