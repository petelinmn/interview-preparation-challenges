using System.Text;

namespace Tasks.CodeReview.Task153_OrderReport;

// ============================================================================
// Задача 153 (code review): отчёт по заказам
// ============================================================================
//
// Коллега прислал код на ревью: «работает, я проверял на своей машине».
// Сначала выпиши замечания (комментариями или на бумаге), потом исправь код.
//
// Что должен делать класс:
//   • Build(orders) возвращает строки "Клиент;Сумма" по убыванию суммы,
//     при равенстве — по имени; затем строку "Средний чек;X".
//   • Суммы с двумя знаками и точкой ("1234.50") при любой культуре сервера.
//   • Отменённые заказы не учитываются.
//   • Пустой список (или одни отменённые) — только "Средний чек;0.00".
//   • orders — ленивая последовательность (например, читается из БД):
//     перечислять её можно только один раз.
//   • Список вызывающего не меняется.
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task153_"
// ============================================================================

public sealed record Order(string Customer, decimal Amount, bool Cancelled = false);

public sealed class OrderReport
{
    public string Build(IEnumerable<Order> orders)
    {
        if (orders is List<Order> list)
        {
            list.RemoveAll(o => o.Cancelled);
        }

        var active = orders.Where(o => !o.Cancelled);
        var totals = active
            .GroupBy(o => o.Customer)
            .Select(g => new { Customer = g.Key, Total = g.Sum(o => o.Amount) })
            .OrderByDescending(x => x.Total);

        var result = new StringBuilder();
        foreach (var row in totals)
            result.Append($"{row.Customer};{row.Total:F2}\n");

        var average = active.Sum(o => o.Amount) / active.Count();
        result.Append($"Средний чек;{average:F2}");
        return result.ToString();
    }
}
