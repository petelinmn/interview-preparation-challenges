namespace Tasks.InterviewTasks.Task102_CartPricing;

// ============================================================================
// Задача 102: расчёт стоимости корзины
// ============================================================================
//
// Контекст. Интернет-магазин считает итог корзины. У постоянных клиентов
// есть скидка за уровень, кроме того, можно ввести купон. Бизнес решил,
// что скидки не суммируются: применяется большая.
//
// Требования:
//   1. Subtotal = сумма UnitPrice * Quantity. Quantity <= 0 или
//      UnitPrice < 0 -> ArgumentException. items == null ->
//      ArgumentNullException. Пустая корзина -> все суммы 0,
//      репозитории не вызываются.
//   2. Скидка за уровень: Regular 0%, Silver 5%, Gold 10%.
//   3. Купон. couponCode null или из пробелов -> купон не ищется.
//      Иначе в Find передаётся код после Trim и ToUpperInvariant.
//      Купон применим, если найден, сейчас < ExpiresAt (время только
//      из TimeProvider) и Subtotal >= MinSubtotal. Неприменимый купон
//      не ошибка, он просто игнорируется.
//   4. Применяется одна скидка — с большим процентом. При равенстве
//      применяется купон. AppliedCoupon — код купона, если применён он,
//      иначе null.
//   5. Процент ограничивается диапазоном [0, 100].
//      Discount = Round(Subtotal * процент / 100, 2, AwayFromZero).
//      Total = Subtotal - Discount.
//   6. Уровень клиента и купон не зависят друг от друга: запросы к двум
//      репозиториям идут параллельно.
//   7. Зависимость null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Суммируются ли скидки? От какой
//     суммы считается процент? Как округлять?)
//   • Почему время берётся из TimeProvider, а не из DateTime.UtcNow?
//   • Почему decimal, а не double?
//   • Где проверять, что Subtotal >= MinSubtotal: до скидки или после?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task102"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Запусти обе задачи, сохрани их в переменные, потом await каждую.
//   2. Math.Clamp работает и для decimal.
// ============================================================================

public sealed record CartItem(string Sku, decimal UnitPrice, int Quantity);

public sealed record Coupon(string Code, decimal Percent, decimal MinSubtotal, DateTimeOffset ExpiresAt);

public interface ICouponRepository
{
    Task<Coupon?> Find(string code);
}

public enum CustomerTier
{
    Regular,
    Silver,
    Gold,
}

public interface ICustomerRepository
{
    Task<CustomerTier> GetTier(long customerId);
}

public sealed record PriceBreakdown(decimal Subtotal, decimal Discount, decimal Total, string? AppliedCoupon);

public class CartPricingService
{
    public CartPricingService(ICouponRepository coupons, ICustomerRepository customers, TimeProvider? timeProvider = null)
    {
        throw new NotImplementedException();
    }

    public Task<PriceBreakdown> CalculateAsync(long customerId, IReadOnlyList<CartItem> items, string? couponCode)
    {
        throw new NotImplementedException();
    }
}
