namespace Tasks.Task150_TimerQueue;

// ============================================================================
// Задача 150: очередь таймеров (SortedSet + Dictionary)
// ============================================================================
//
// Контекст. Планировщик хранит таймеры «в момент at сработать для id».
// Время — просто long (тики), чтобы не зависеть от часов.
//
// Требования:
//   1. Schedule(id, at) — ставит таймер. Если таймер с таким id уже есть,
//      переносит его на новое время (старого больше нет).
//      id null/пустой -> ArgumentException.
//   2. Cancel(id) — true, если таймер был.
//   3. PopDue(now) — достаёт и возвращает id всех таймеров с at <= now:
//      по возрастанию at, при равных at — в порядке постановки (первым тот,
//      кого поставили раньше). Достав, удаляет их.
//   4. NextAt — время ближайшего таймера или null, O(log n).
//   5. Count — число таймеров.
//   6. Перенос таймера на то же время ставит его в конец очереди среди
//      равных at (он считается поставленным заново).
//
// Подумай, прежде чем писать:
//   • Как отличить двух таймеров с одним at? (Порядковый номер постановки.)
//   • Как найти таймер по id, чтобы отменить его в SortedSet? (Нужно знать
//     его ключ (at, seq, id): храни рядом словарь id -> ключ.)
//   • Можно ли PriorityQueue? (Нет эффективной отмены/переноса.)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task150_"
// ============================================================================

public sealed class TimerQueue
{
    public int Count => throw new NotImplementedException();

    public long? NextAt => throw new NotImplementedException();

    public void Schedule(string id, long at) => throw new NotImplementedException();

    public bool Cancel(string id) => throw new NotImplementedException();

    public IReadOnlyList<string> PopDue(long now) => throw new NotImplementedException();
}
