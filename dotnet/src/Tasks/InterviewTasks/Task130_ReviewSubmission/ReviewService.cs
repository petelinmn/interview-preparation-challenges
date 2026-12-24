namespace Tasks.InterviewTasks.Task130_ReviewSubmission;

// ============================================================================
// Задача 130: отзыв на товар
// ============================================================================
//
// Контекст. Пользователь оставляет отзыв: оценка от 1 до 5 и необязательный
// текст. Отзыв можно оставить только на товар, который ему доставили,
// и только один раз на товар.
//
// Требования:
//   1. productId пустой -> ArgumentException. rating вне 1..5 ->
//      ArgumentOutOfRangeException. Обе проверки до обращения к зависимостям.
//   2. Текст обрезается по краям. Пустой или из одних пробелов текст
//      считается отсутствующим (null): отзыв только с оценкой разрешён.
//   3. Текст длиннее 2000 символов (после обрезки) -> Rejected.
//      Текст с запрещёнными словами (ITextModerator) -> Rejected.
//      В обоих случаях в хранилище и в историю покупок не ходим.
//   4. Порядок проверок: валидация, модерация, доставка (HasDeliveredAsync;
//      false -> NotPurchased), дубль (ExistsAsync; true -> AlreadyReviewed).
//      Дальше AddAsync. Если проверка не прошла, остальные не вызываются.
//   5. Опубликованный отзыв возвращается в результате. CreatedAt берётся
//      из TimeProvider, Text — обрезанный.
//   6. Исключения зависимостей пробрасываются наружу. CancellationToken
//      передаётся в каждую асинхронную зависимость.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Можно ли править отзыв? Что с
//     возвратом товара? Нужна ли премодерация?)
//   • Два одинаковых запроса пришли одновременно. Оба пройдут ExistsAsync.
//     Как гарантировать «один отзыв на товар»? (Подсказка: уникальный
//     индекс в БД, а не проверка в коде.)
//   • Почему validation идёт до любых вызовов?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task130_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Сначала вся синхронная работа: валидация, Trim, длина, модератор.
//   2. Потом цепочка async-проверок с ранним возвратом.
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

    public ReviewService(
        IPurchaseHistory purchases,
        IReviewStore reviews,
        ITextModerator moderator,
        TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public Task<ReviewResult> SubmitAsync(
        long userId,
        string productId,
        int rating,
        string? text,
        CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
