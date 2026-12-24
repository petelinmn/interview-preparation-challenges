namespace Tasks.InterviewTasks.Task130_ReviewSubmission.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 130. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Правка и удаление отзыва? Влияет на «один отзыв на товар».
//   • Возврат товара после отзыва: отзыв остаётся?
//   • Нужна ли премодерация (статус Pending) вместо мгновенной публикации?
//
// Разбор. Дешёвые проверки (аргументы, длина, модератор) идут первыми: они
// работают в памяти и не нагружают БД. Дорогие вызовы — после них, и каждый
// следующий делается, только если предыдущий прошёл.
//
// Гонка. ExistsAsync + AddAsync — это «проверить, потом записать». Два
// параллельных запроса могут оба увидеть «нет отзыва» и оба записать.
// Правильная защита — уникальный индекс (UserId, ProductId) в БД: второй
// AddAsync упадёт, и ошибку нужно превратить в AlreadyReviewed. Проверка
// ExistsAsync остаётся как быстрый путь с понятным ответом.
//
// Что обычно спрашивают дальше:
//   • Как обработать нарушение уникального индекса?
//   • Как пересчитывать средний рейтинг товара (инкрементально или фоном)?
// ============================================================================

public interface IPurchaseHistory
{
    Task<bool> HasDeliveredAsync(long userId, string productId, CancellationToken ct);
}

public interface IReviewStore
{
    Task<bool> ExistsAsync(long userId, string productId, CancellationToken ct);
    Task AddAsync(Review review, CancellationToken ct);
}

public interface ITextModerator
{
    bool ContainsBannedWords(string text);
}

public sealed record Review(long UserId, string ProductId, int Rating, string? Text, DateTimeOffset CreatedAt);

public enum ReviewStatus
{
    Published,
    NotPurchased,
    AlreadyReviewed,
    Rejected,
}

public sealed record ReviewResult(ReviewStatus Status, Review? Review = null);

public class ReviewService
{
    public const int MaxTextLength = 2000;

    private readonly IPurchaseHistory _purchases;
    private readonly IReviewStore _reviews;
    private readonly ITextModerator _moderator;
    private readonly TimeProvider _timeProvider;

    public ReviewService(
        IPurchaseHistory purchases,
        IReviewStore reviews,
        ITextModerator moderator,
        TimeProvider timeProvider)
    {
        _purchases = purchases ?? throw new ArgumentNullException(nameof(purchases));
        _reviews = reviews ?? throw new ArgumentNullException(nameof(reviews));
        _moderator = moderator ?? throw new ArgumentNullException(nameof(moderator));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<ReviewResult> SubmitAsync(
        long userId,
        string productId,
        int rating,
        string? text,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(productId);
        ArgumentOutOfRangeException.ThrowIfLessThan(rating, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rating, 5);

        var cleanText = string.IsNullOrWhiteSpace(text) ? null : text.Trim();
        if (cleanText is not null &&
            (cleanText.Length > MaxTextLength || _moderator.ContainsBannedWords(cleanText)))
            return new ReviewResult(ReviewStatus.Rejected);

        if (!await _purchases.HasDeliveredAsync(userId, productId, ct))
            return new ReviewResult(ReviewStatus.NotPurchased);

        if (await _reviews.ExistsAsync(userId, productId, ct))
            return new ReviewResult(ReviewStatus.AlreadyReviewed);

        var review = new Review(userId, productId, rating, cleanText, _timeProvider.GetUtcNow());
        await _reviews.AddAsync(review, ct);
        return new ReviewResult(ReviewStatus.Published, review);
    }
}
