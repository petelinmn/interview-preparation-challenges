namespace Tasks.InterviewTasks.Task124_AvatarUpload;

// ============================================================================
// Задача 124: загрузка аватара
// ============================================================================
//
// Контекст. Пользователь загружает новую картинку профиля. Её нужно
// проверить, ужать до квадрата 256x256, положить в хранилище файлов
// и привязать к профилю. Старый аватар больше не нужен. Хранилище и база
// профилей — разные системы, общей транзакции у них нет.
//
// Требования:
//   1. UpdateAvatarAsync(userId, image, contentType) возвращает AvatarResult.
//   2. image null или пустой -> ArgumentException.
//      contentType не "image/png" и не "image/jpeg" (без учёта регистра)
//      -> UnsupportedType. Больше MaxBytes -> TooLarge. В этих случаях
//      никакие зависимости не вызываются.
//   3. Порядок работы:
//        • узнать текущий аватар (GetAvatarId). Если профиля нет, метод
//          бросает KeyNotFoundException — она пробрасывается, а картинка
//          даже не обрабатывается;
//        • ужать картинку до AvatarSize;
//        • загрузить результат в хранилище;
//        • записать новый id в профиль;
//        • удалить старый файл, если он был.
//   4. Если запись в профиль упала, новый файл удаляется (иначе он
//      останется мусором навсегда), а наружу летит исходное исключение.
//      Ошибка этого удаления не должна его подменить.
//   5. Ошибка удаления старого файла не ломает результат: аватар уже
//      обновлён.
//   6. Успех -> Updated с id нового файла.
//   7. Зависимость null -> ArgumentNullException.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Можно ли верить contentType от
//     клиента? Нужен ли старый аватар для отката?)
//   • Почему старый файл удаляется после записи в профиль, а не до?
//   • Что останется в системе, если упасть на каждом из шагов?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task124"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Нарисуй шаги и для каждого — что нужно убрать, если упасть сразу
//      после него.
//   2. try { set } catch { try { delete new } catch { } throw; }.
// ============================================================================

public interface IImageProcessor
{
    Task<byte[]> ResizeToSquare(byte[] image, int size, CancellationToken cancellationToken);
}

public interface IBlobStorage
{
    Task<string> Upload(byte[] data, string contentType, CancellationToken cancellationToken);
    Task Delete(string blobId, CancellationToken cancellationToken);
}

public interface IUserProfiles
{
    /// <summary>Текущий аватар или null. Нет профиля -> KeyNotFoundException.</summary>
    Task<string?> GetAvatarId(long userId, CancellationToken cancellationToken);
    Task SetAvatarId(long userId, string blobId, CancellationToken cancellationToken);
}

public enum AvatarStatus
{
    Updated,
    UnsupportedType,
    TooLarge,
}

public sealed record AvatarResult(AvatarStatus Status, string? BlobId = null);

public class AvatarService
{
    public const int MaxBytes = 5 * 1024 * 1024;
    public const int AvatarSize = 256;

    public AvatarService(IImageProcessor images, IBlobStorage storage, IUserProfiles profiles)
    {
        throw new NotImplementedException();
    }

    public Task<AvatarResult> UpdateAvatarAsync(
        long userId,
        byte[] image,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        throw new NotImplementedException();
    }
}
