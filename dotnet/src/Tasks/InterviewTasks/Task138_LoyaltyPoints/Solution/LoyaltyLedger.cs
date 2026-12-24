namespace Tasks.InterviewTasks.Task138_LoyaltyPoints.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 138. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • Откуда брать «сейчас»: от серверных часов (как здесь) или передавать
//     дату операции? Для воспроизводимости тестов — TimeProvider.
//   • Нужна ли история (кто и когда списал)? Тогда вместо хранения только
//     остатка нужен журнал операций.
//
// Разбор.
//   • Партии. Хранить один «баланс» нельзя: часть баллов сгорает раньше
//     остальных. Поэтому список партий с датой сгорания.
//   • FIFO. Новая партия всегда сгорает позже предыдущих (срок одинаков),
//     поэтому список по времени начисления уже упорядочен и по сроку
//     сгорания. Списание идёт с начала списка. Если срок зависит от
//     партии — нужна сортировка по ExpiresAt.
//   • Атомарность. Проверка баланса и списание выполняются под одним lock.
//     Иначе два потока увидели бы 100 баллов и оба списали бы по 80.
//   • Всё или ничего. Сначала считаем, хватает ли живых баллов, и только
//     потом меняем партии.
//   • Очистка. Мёртвые партии удаляются при любом обращении пользователя.
//     Фоновая очистка для «замолчавших» пользователей — отдельная задача.
//
// Что обычно спрашивают дальше:
//   • Как сделать это в БД (SELECT ... FOR UPDATE, уровни изоляции)?
//   • Как уведомлять «ваши баллы скоро сгорят»?
// ============================================================================

public class LoyaltyLedger
{
    public const int LifetimeDays = 365;

    private sealed class Lot(int points, DateTimeOffset expiresAt)
    {
        public int Points = points;
        public DateTimeOffset ExpiresAt { get; } = expiresAt;
    }

    private readonly TimeProvider _timeProvider;
    private readonly Dictionary<long, List<Lot>> _lots = new();
    private readonly object _sync = new();

    public LoyaltyLedger(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public int TrackedUsers
    {
        get { lock (_sync) return _lots.Count; }
    }

    public void Earn(long userId, int points)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(points, 0);

        lock (_sync)
        {
            var now = _timeProvider.GetUtcNow();
            var lots = LiveLots(userId, now, create: true)!;
            lots.Add(new Lot(points, now.AddDays(LifetimeDays)));
        }
    }

    public int Balance(long userId)
    {
        lock (_sync)
        {
            var lots = LiveLots(userId, _timeProvider.GetUtcNow(), create: false);
            return lots?.Sum(l => l.Points) ?? 0;
        }
    }

    public bool TrySpend(long userId, int points)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(points, 0);

        lock (_sync)
        {
            var lots = LiveLots(userId, _timeProvider.GetUtcNow(), create: false);
            if (lots is null || lots.Sum(l => l.Points) < points)
                return false;

            var left = points;
            foreach (var lot in lots.OrderBy(l => l.ExpiresAt))
            {
                var take = Math.Min(lot.Points, left);
                lot.Points -= take;
                left -= take;
                if (left == 0)
                    break;
            }

            lots.RemoveAll(l => l.Points == 0);
            if (lots.Count == 0)
                _lots.Remove(userId);
            return true;
        }
    }

    public int ExpiringWithin(long userId, TimeSpan window)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(window, TimeSpan.Zero);

        lock (_sync)
        {
            var now = _timeProvider.GetUtcNow();
            var lots = LiveLots(userId, now, create: false);
            return lots?.Where(l => l.ExpiresAt <= now + window).Sum(l => l.Points) ?? 0;
        }
    }

    // Возвращает живые партии пользователя, выкинув мёртвые. Вызывать под lock.
    private List<Lot>? LiveLots(long userId, DateTimeOffset now, bool create)
    {
        if (!_lots.TryGetValue(userId, out var lots))
        {
            if (!create)
                return null;
            return _lots[userId] = [];
        }

        lots.RemoveAll(l => now >= l.ExpiresAt);
        if (lots.Count == 0 && !create)
        {
            _lots.Remove(userId);
            return null;
        }

        return lots;
    }
}
