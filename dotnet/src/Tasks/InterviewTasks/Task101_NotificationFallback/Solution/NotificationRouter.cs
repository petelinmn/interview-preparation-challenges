namespace Tasks.InterviewTasks.Task101_NotificationFallback.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 101. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • По очереди или во все каналы сразу? (По очереди: иначе человек
//     получит один код трижды, а SMS стоят денег.)
//   • Есть ли таймаут на канал? (Здесь нет; подходящий приём — задача 97.)
//   • Нужно ли сохранять, через какой канал доставили?
//
// Почему последовательно. Параллельная отправка быстрее, но сломает
// требование «первый успешный — конец»: остальные каналы уже будут
// отправлены. Цепочка запасных вариантов — это цикл с break.
//
// Настройки — вспомогательные данные. Если сервис настроек лежит,
// важнее доставить уведомление хоть как-то, чем упасть. Отсюда
// try/catch вокруг GetPreferredChannels и порядок по умолчанию.
//
// Отмена. Фильтр `when (!ct.IsCancellationRequested)` пропускает
// OperationCanceledException наружу: пользователь ушёл, пробовать
// остальные каналы бессмысленно, а записать отменённый канал в Failed
// было бы неправдой.
//
// Словарь каналов строится один раз в конструкторе. ToDictionary бросил
// бы ArgumentException на дубликате сам, но с непонятным текстом;
// явная проверка даёт понятную ошибку.
//
// Что обычно спрашивают дальше:
//   • Таймаут на каждый канал и общий дедлайн.
//   • Канал, который «упал», но на самом деле доставил (таймаут после
//     отправки). Идемпотентность: id уведомления, чтобы не дублировать.
//   • Circuit breaker для канала, который лежит (задача 19).
// ============================================================================

public enum Channel
{
    Push,
    Sms,
    Email,
}

public interface INotificationChannel
{
    Channel Kind { get; }

    Task Send(long userId, string text, CancellationToken cancellationToken);
}

public interface IUserSettings
{
    Task<IReadOnlyList<Channel>> GetPreferredChannels(long userId);
}

public sealed record DeliveryResult(Channel? DeliveredVia, IReadOnlyList<Channel> FailedChannels);

public class NotificationRouter
{
    public static readonly IReadOnlyList<Channel> DefaultOrder = [Channel.Push, Channel.Sms, Channel.Email];

    private readonly Dictionary<Channel, INotificationChannel> _channels = new();
    private readonly IUserSettings _settings;

    public NotificationRouter(IEnumerable<INotificationChannel> channels, IUserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(channels);
        ArgumentNullException.ThrowIfNull(settings);

        foreach (var channel in channels)
        {
            ArgumentNullException.ThrowIfNull(channel, nameof(channels));
            if (!_channels.TryAdd(channel.Kind, channel))
                throw new ArgumentException($"Channel {channel.Kind} is registered twice.", nameof(channels));
        }

        _settings = settings;
    }

    public async Task<DeliveryResult> NotifyAsync(long userId, string text, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(text);
        cancellationToken.ThrowIfCancellationRequested();

        var order = await GetOrderAsync(userId);
        var failed = new List<Channel>();

        foreach (var kind in order.Distinct())
        {
            if (!_channels.TryGetValue(kind, out var channel))
                continue;

            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await channel.Send(userId, text, cancellationToken);
                return new DeliveryResult(kind, failed);
            }
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
            {
                // В реальном коде — лог с причиной.
                failed.Add(kind);
            }
        }

        return new DeliveryResult(null, failed);
    }

    private async Task<IReadOnlyList<Channel>> GetOrderAsync(long userId)
    {
        try
        {
            var preferred = await _settings.GetPreferredChannels(userId);
            return preferred is { Count: > 0 } ? preferred : DefaultOrder;
        }
        catch (Exception)
        {
            return DefaultOrder;
        }
    }
}
