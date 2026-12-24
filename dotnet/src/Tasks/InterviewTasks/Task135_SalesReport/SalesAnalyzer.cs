namespace Tasks.InterviewTasks.Task135_SalesReport;

// ============================================================================
// Задача 135: отчёт по продажам (LINQ)
// ============================================================================
//
// Контекст. Есть список продаж. Нужно ответить на четыре вопроса
// аналитика. Все методы чистые: ничего не меняют во входном списке.
//
// Требования:
//   1. Revenue продажи = Quantity * UnitPrice. sales == null ->
//      ArgumentNullException во всех методах.
//   2. TotalRevenue(sales) — сумма выручки; для пустого списка 0.
//   3. TopProducts(sales, n) — n товаров с наибольшей выручкой (по всем
//      регионам и датам), по убыванию. При равной выручке — по названию
//      (ordinal, по возрастанию). n < 1 -> ArgumentOutOfRangeException.
//      Если товаров меньше n, вернуть сколько есть.
//   4. MonthlyRevenue(sales) — выручка по месяцам, по возрастанию даты.
//      Месяцы без продаж между первым и последним месяцем включаются
//      с нулевой выручкой. Пустой список -> пустой результат.
//   5. BestRegionPerProduct(sales) — для каждого товара регион с наибольшей
//      выручкой по этому товару. При равенстве — регион, который раньше
//      по алфавиту (ordinal).
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Размер данных? Деньги — decimal?
//     Нужна ли ленивость?)
//   • Чем GroupBy + Sum отличается от цикла с Dictionary по сложности?
//   • Почему при равенстве нужен второй ключ сортировки?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task135_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. GroupBy(x => x.Product).Select(g => new { g.Key, Sum = g.Sum(...) }).
//   2. OrderByDescending(...).ThenBy(..., StringComparer.Ordinal).
//   3. Месяцы: пройти от первого месяца до последнего и взять сумму или 0.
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
        throw new NotImplementedException();
    }

    public static IReadOnlyList<ProductRevenue> TopProducts(IEnumerable<Sale> sales, int n)
    {
        throw new NotImplementedException();
    }

    public static IReadOnlyList<MonthRevenue> MonthlyRevenue(IEnumerable<Sale> sales)
    {
        throw new NotImplementedException();
    }

    public static IReadOnlyDictionary<string, string> BestRegionPerProduct(IEnumerable<Sale> sales)
    {
        throw new NotImplementedException();
    }
}
