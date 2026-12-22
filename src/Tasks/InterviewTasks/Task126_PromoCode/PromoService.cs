namespace Tasks.InterviewTasks.Task126_PromoCode;

// ============================================================================
// Задача 126: применение промокода
// ============================================================================
//
// Контекст. Маркетинг раздаёт промокоды: «SPRING20 — 20% на заказ от 1000,
// не больше 500 рублей, до конца марта, первые 1000 человек». Покупатель
// вводит код в корзине. Коды любят перебирать и использовать дважды,
// поэтому правила должны соблюдаться строго.
//
// Требования:
//   1. RedeemAsync(code, userId, orderTotal) возвращает PromoResult.
//      Код обрезается по краям и приводится к верхнему регистру.
//      Пустой код -> ArgumentException, orderTotal <= 0 ->
//      ArgumentOutOfRangeException.
//   2. Проверки по порядку:
//        • кода нет -> NotFound;
//        • now < StartsAt -> NotStarted; now >= EndsAt -> Expired;
//        • orderTotal < MinOrderTotal -> OrderTooSmall;
//        • пользователь уже использовал код (HasRedeemed) -> AlreadyUsed.
//   3. Затем атомарная попытка TryRedeem(code, userId, MaxRedemptions).
//      Она сама учитывает и общий лимит, и одновременные запросы одного
//      пользователя. Её ответ:
//        • Redeemed -> Applied со скидкой;
//        • LimitReached -> LimitReached;
//        • AlreadyRedeemed -> AlreadyUsed.
//   4. Скидка: orderTotal * Percent / 100, округление до копеек
//      (MidpointRounding.AwayFromZero), но не больше MaxDiscount.
//      В остальных статусах Discount = 0.
//   5. Пока не прошли проверки п.2, TryRedeem не вызывается.
//   6. Время — только из TimeProvider. Зависимость null ->
//      ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Что, если заказ потом отменят —
//     вернуть использование? Можно ли сочетать с другими скидками?)
//   • Зачем отдельная атомарная операция, если уже есть HasRedeemed
//     и можно посчитать число использований?
//   • Почему скидку считают в decimal и где именно округлять?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task126"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Цепочка if с ранним return для каждой проверки.
//   2. Math.Min(Math.Round(..., 2, MidpointRounding.AwayFromZero), MaxDiscount).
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
    public PromoService(IPromoStore store, TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public Task<PromoResult> RedeemAsync(string code, long userId, decimal orderTotal, CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
