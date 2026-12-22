namespace Tasks.InterviewTasks.Task102_CartPricing.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 102. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Скидки суммируются или берётся большая? Последовательно (сначала
//     одна, потом вторая от остатка) или от исходной суммы?
//   • Округление: до копеек, по какому правилу?
//   • Купон просрочен — показать пользователю причину? (Здесь — молча
//     игнорируем; в реальном API стоит вернуть причину.)
//
// Время из TimeProvider: иначе тест «купон истёк» пришлось бы писать
// с настоящими датами, и он сломался бы через год. Текущее время — такая
// же зависимость, как база.
//
// decimal для денег: double не представляет 0.1 точно, и суммы
// расходятся на копейки.
//
// Минимальная сумма купона проверяется по Subtotal — до скидки. Иначе
// получилась бы циклическая зависимость: скидка зависит от суммы после
// скидки.
//
// Параллельность: два независимых запроса запускаются сразу, потом
// ожидаются. Купон ищется только если код передан — Task.FromResult(null)
// вместо лишнего вызова.
//
// Валидация позиций — до любых запросов: некорректная корзина не должна
// стоить походов в базу.
//
// Что обычно спрашивают дальше:
//   • Правила скидок как стратегии (IDiscountRule) — расширяемость без
//     правки сервиса.
//   • Купон «на одно использование»: гонка двух заказов с одним купоном.
//     Нужна атомарная пометка «использован» при оформлении, а не при
//     расчёте.
//   • Скидка в фиксированной сумме, а не в процентах.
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
    private readonly ICouponRepository _coupons;
    private readonly ICustomerRepository _customers;
    private readonly TimeProvider _time;

    public CartPricingService(ICouponRepository coupons, ICustomerRepository customers, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(coupons);
        ArgumentNullException.ThrowIfNull(customers);

        _coupons = coupons;
        _customers = customers;
        _time = timeProvider ?? TimeProvider.System;
    }

    public async Task<PriceBreakdown> CalculateAsync(long customerId, IReadOnlyList<CartItem> items, string? couponCode)
    {
        ArgumentNullException.ThrowIfNull(items);

        var subtotal = 0m;
        foreach (var item in items)
        {
            ArgumentNullException.ThrowIfNull(item, nameof(items));
            if (item.Quantity <= 0)
                throw new ArgumentException($"Quantity of {item.Sku} must be positive.", nameof(items));
            if (item.UnitPrice < 0)
                throw new ArgumentException($"Price of {item.Sku} must not be negative.", nameof(items));

            subtotal += item.UnitPrice * item.Quantity;
        }

        if (items.Count == 0)
            return new PriceBreakdown(0, 0, 0, null);

        // Оба запроса стартуют сразу.
        var tierTask = _customers.GetTier(customerId);
        var couponTask = string.IsNullOrWhiteSpace(couponCode)
            ? Task.FromResult<Coupon?>(null)
            : _coupons.Find(couponCode.Trim().ToUpperInvariant());

        var tierPercent = TierPercent(await tierTask);
        var coupon = await couponTask;

        var couponApplies = coupon is not null
            && _time.GetUtcNow() < coupon.ExpiresAt
            && subtotal >= coupon.MinSubtotal;

        var useCoupon = couponApplies && coupon!.Percent >= tierPercent;
        var percent = Math.Clamp(useCoupon ? coupon!.Percent : tierPercent, 0m, 100m);

        var discount = Math.Round(subtotal * percent / 100m, 2, MidpointRounding.AwayFromZero);
        return new PriceBreakdown(subtotal, discount, subtotal - discount, useCoupon ? coupon!.Code : null);
    }

    private static decimal TierPercent(CustomerTier tier) => tier switch
    {
        CustomerTier.Silver => 5m,
        CustomerTier.Gold => 10m,
        _ => 0m,
    };
}
