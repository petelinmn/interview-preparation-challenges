namespace Tasks.InterviewTasks.Task126_PromoCode.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 126. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Списывать использование при вводе кода или при оплате? Если при
//     вводе, брошенные корзины съедят лимит. Обычно резервируют при
//     оформлении и окончательно списывают при оплате.
//   • Заказ отменили — использование возвращается?
//   • Сочетается ли код с другими скидками (задача 102)?
//
// Почему нужен атомарный TryRedeem. Наивно:
//
//   if (count < max && !HasRedeemed(user)) Insert(user);
//
// Два запроса одновременно оба видят count = 999 и оба вставляют: лимит
// превышен. Или один пользователь жмёт кнопку дважды и получает две
// скидки. Проверить и записать нужно одной операцией хранилища:
// уникальный индекс (code, userId) плюс UPDATE counter SET used = used + 1
// WHERE used < max в одной транзакции.
//
// Зачем тогда HasRedeemed? Это дешёвая предварительная проверка для
// понятного ответа в обычном случае. Безопасность обеспечивает только
// TryRedeem, поэтому его AlreadyRedeemed тоже превращается в AlreadyUsed.
//
// Порядок проверок — от дешёвых к дорогим и от общих к частным. Все они
// идут до TryRedeem: нельзя тратить лимит на заказ, который не подходит
// по сумме.
//
// Деньги — decimal. Округление один раз, в конце, до копеек, с явным
// правилом (AwayFromZero: 0,005 -> 0,01). Потолок MaxDiscount применяется
// после округления.
//
// Что обычно спрашивают дальше:
//   • Защита от перебора кодов: ограничение попыток на пользователя
//     (задача 111).
//   • Персональные коды (код привязан к одному пользователю).
//   • Резерв на время оформления с TTL.
// ============================================================================

public sealed record PromoCode(
    string Code,
    decimal Percent,
    decimal MaxDiscount,
    decimal MinOrderTotal,
    int MaxRedemptions,
    DateTimeOffset StartsAt,
    DateTimeOffset EndsAt);

public enum RedeemOutcome
{
    Redeemed,
    LimitReached,
    AlreadyRedeemed,
}

public interface IPromoStore
{
    Task<PromoCode?> Find(string code, CancellationToken cancellationToken);
    Task<bool> HasRedeemed(string code, long userId, CancellationToken cancellationToken);

    /// <summary>Атомарно: проверяет лимит и повтор пользователя и записывает использование.</summary>
    Task<RedeemOutcome> TryRedeem(string code, long userId, int maxRedemptions, CancellationToken cancellationToken);
}

public enum PromoStatus
{
    Applied,
    NotFound,
    NotStarted,
    Expired,
    OrderTooSmall,
    AlreadyUsed,
    LimitReached,
}

public sealed record PromoResult(PromoStatus Status, decimal Discount);

public class PromoService
{
    private readonly IPromoStore _store;
    private readonly TimeProvider _time;

    public PromoService(IPromoStore store, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(timeProvider);
        _store = store;
        _time = timeProvider;
    }

    public async Task<PromoResult> RedeemAsync(string code, long userId, decimal orderTotal, CancellationToken cancellationToken = default)
    {
        var normalized = (code ?? "").Trim().ToUpperInvariant();
        if (normalized.Length == 0)
            throw new ArgumentException("Code is required.", nameof(code));
        if (orderTotal <= 0)
            throw new ArgumentOutOfRangeException(nameof(orderTotal));

        var promo = await _store.Find(normalized, cancellationToken);
        if (promo is null)
            return Fail(PromoStatus.NotFound);

        var now = _time.GetUtcNow();
        if (now < promo.StartsAt)
            return Fail(PromoStatus.NotStarted);
        if (now >= promo.EndsAt)
            return Fail(PromoStatus.Expired);

        if (orderTotal < promo.MinOrderTotal)
            return Fail(PromoStatus.OrderTooSmall);

        if (await _store.HasRedeemed(normalized, userId, cancellationToken))
            return Fail(PromoStatus.AlreadyUsed);

        var outcome = await _store.TryRedeem(normalized, userId, promo.MaxRedemptions, cancellationToken);
        return outcome switch
        {
            RedeemOutcome.Redeemed => new PromoResult(PromoStatus.Applied, Discount(promo, orderTotal)),
            RedeemOutcome.LimitReached => Fail(PromoStatus.LimitReached),
            RedeemOutcome.AlreadyRedeemed => Fail(PromoStatus.AlreadyUsed),
            _ => throw new InvalidOperationException($"Unknown outcome {outcome}."),
        };
    }

    private static decimal Discount(PromoCode promo, decimal orderTotal)
    {
        var raw = Math.Round(orderTotal * promo.Percent / 100m, 2, MidpointRounding.AwayFromZero);
        return Math.Min(raw, promo.MaxDiscount);
    }

    private static PromoResult Fail(PromoStatus status) => new(status, 0m);
}
