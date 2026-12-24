namespace Tasks.InterviewTasks.Task135_SalesReport.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 135. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Сколько продаж? Миллионы строк обычно считает БД (GROUP BY), а не
//     LINQ в памяти.
//   • Деньги — decimal, не double: 0.1 + 0.2 != 0.3 в double.
//
// Разбор.
//   • Тай-брейк. OrderByDescending для равных ключей оставляет исходный
//     порядок (сортировка устойчива), но он зависит от входа. Явный
//     ThenBy даёт результат, который не зависит от порядка продаж.
//   • Месяцы без продаж. GroupBy вернёт только месяцы, где что-то было.
//     Чтобы заполнить дыры, идём от первого месяца к последнему и ищем
//     сумму в словаре.
//   • Сравнение строк. Ordinal быстрее и не зависит от культуры:
//     результат одинаков на любой машине.
//   • Ленивость. Select и OrderBy откладывают работу; в конце ToList,
//     чтобы вернуть готовый список, а не запрос.
//
// Что обычно спрашивают дальше:
//   • Как посчитать нарастающий итог по месяцам?
//   • Как сделать то же в SQL (оконные функции)?
// ============================================================================

public sealed record Sale(string Product, string Region, DateOnly Date, int Quantity, decimal UnitPrice)
{
    public decimal Revenue => Quantity * UnitPrice;
}

public sealed record ProductRevenue(string Product, decimal Revenue);

public sealed record MonthRevenue(int Year, int Month, decimal Revenue);

public static class SalesAnalyzer
{
    public static decimal TotalRevenue(IEnumerable<Sale> sales)
    {
        ArgumentNullException.ThrowIfNull(sales);
        return sales.Sum(s => s.Revenue);
    }

    public static IReadOnlyList<ProductRevenue> TopProducts(IEnumerable<Sale> sales, int n)
    {
        ArgumentNullException.ThrowIfNull(sales);
        ArgumentOutOfRangeException.ThrowIfLessThan(n, 1);

        return sales
            .GroupBy(s => s.Product)
            .Select(g => new ProductRevenue(g.Key, g.Sum(s => s.Revenue)))
            .OrderByDescending(p => p.Revenue)
            .ThenBy(p => p.Product, StringComparer.Ordinal)
            .Take(n)
            .ToList();
    }

    public static IReadOnlyList<MonthRevenue> MonthlyRevenue(IEnumerable<Sale> sales)
    {
        ArgumentNullException.ThrowIfNull(sales);

        var byMonth = sales
            .GroupBy(s => (s.Date.Year, s.Date.Month))
            .ToDictionary(g => g.Key, g => g.Sum(s => s.Revenue));
        if (byMonth.Count == 0)
            return [];

        var first = byMonth.Keys.Min();
        var last = byMonth.Keys.Max();
        var result = new List<MonthRevenue>();
        for (var month = new DateOnly(first.Year, first.Month, 1);
             month <= new DateOnly(last.Year, last.Month, 1);
             month = month.AddMonths(1))
        {
            result.Add(new MonthRevenue(
                month.Year, month.Month, byMonth.GetValueOrDefault((month.Year, month.Month))));
        }

        return result;
    }

    public static IReadOnlyDictionary<string, string> BestRegionPerProduct(IEnumerable<Sale> sales)
    {
        ArgumentNullException.ThrowIfNull(sales);

        return sales
            .GroupBy(s => s.Product)
            .ToDictionary(
                g => g.Key,
                g => g.GroupBy(s => s.Region)
                    .Select(r => (Region: r.Key, Revenue: r.Sum(s => s.Revenue)))
                    .OrderByDescending(r => r.Revenue)
                    .ThenBy(r => r.Region, StringComparer.Ordinal)
                    .First().Region);
    }
}
