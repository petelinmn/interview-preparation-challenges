namespace Tasks.InterviewTasks.Task124_AvatarUpload.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 124. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Можно ли верить contentType от клиента? Нет: настоящий формат
//     определяют по первым байтам файла. В задаче проверка упрощена.
//   • Нужно ли хранить старые аватары (история, модерация)?
//   • Что важнее: не оставить мусор в хранилище или не потерять аватар?
//
// Что останется, если упасть после каждого шага:
//
//   шаг                    упали после него        что делать
//   GetAvatarId            ничего                  ничего
//   ResizeToSquare         ничего                  ничего
//   Upload                 новый файл без ссылки   удалить новый файл
//   SetAvatarId            старый файл без ссылки  удалить старый (best effort)
//   Delete старого         всё чисто               —
//
// Отсюда порядок: старый файл удаляется только после того, как профиль
// указывает на новый. Если удалить его раньше, а SetAvatarId упадёт,
// профиль будет ссылаться на несуществующий файл: у пользователя пропадёт
// аватар.
//
// Компенсация при ошибке SetAvatarId: удаляем новый файл, ошибку удаления
// глотаем и пробрасываем исходное исключение через throw;. Если наоборот
// дать ошибке удаления вылететь, вызывающий увидит «не удалось удалить
// файл» вместо настоящей причины. Удаление идёт с CancellationToken.None:
// если запрос отменили, убрать мусор всё равно нужно.
//
// Профиль проверяется до обработки картинки. Ужать картинку — дорого,
// а для несуществующего пользователя это пустая работа.
//
// Ошибки удаления в реальном коде пишутся в лог, а мусор подбирает
// периодическая чистка: файлы, на которые никто не ссылается.
//
// Что обычно спрашивают дальше:
//   • Определение формата по сигнатуре файла (PNG: 89 50 4E 47).
//   • Защита от «бомб»: маленький файл, который распаковывается в
//     картинку 50000x50000.
//   • Обработка в фоне: сохранить оригинал, ответить сразу, ужать потом.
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

    private static readonly string[] AllowedTypes = ["image/png", "image/jpeg"];

    private readonly IImageProcessor _images;
    private readonly IBlobStorage _storage;
    private readonly IUserProfiles _profiles;

    public AvatarService(IImageProcessor images, IBlobStorage storage, IUserProfiles profiles)
    {
        ArgumentNullException.ThrowIfNull(images);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(profiles);

        _images = images;
        _storage = storage;
        _profiles = profiles;
    }

    public async Task<AvatarResult> UpdateAvatarAsync(
        long userId,
        byte[] image,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        if (image is null || image.Length == 0)
            throw new ArgumentException("Image is required.", nameof(image));

        var type = AllowedTypes.FirstOrDefault(t => string.Equals(t, contentType, StringComparison.OrdinalIgnoreCase));
        if (type is null)
            return new AvatarResult(AvatarStatus.UnsupportedType);

        if (image.Length > MaxBytes)
            return new AvatarResult(AvatarStatus.TooLarge);

        var oldId = await _profiles.GetAvatarId(userId, cancellationToken);

        var resized = await _images.ResizeToSquare(image, AvatarSize, cancellationToken);
        var newId = await _storage.Upload(resized, type, cancellationToken);

        try
        {
            await _profiles.SetAvatarId(userId, newId, cancellationToken);
        }
        catch
        {
            await TryDeleteAsync(newId);
            throw;
        }

        if (oldId is not null)
            await TryDeleteAsync(oldId);

        return new AvatarResult(AvatarStatus.Updated, newId);
    }

    private async Task TryDeleteAsync(string blobId)
    {
        try
        {
            await _storage.Delete(blobId, CancellationToken.None);
        }
        catch (Exception)
        {
            // В реальном коде — лог. Мусор подберёт периодическая чистка.
        }
    }
}
