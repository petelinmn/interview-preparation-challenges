namespace Tasks.Task145_BookingCalendar;

// ============================================================================
// Задача 145: календарь бронирований (SortedSet.GetViewBetween)
// ============================================================================
//
// Контекст. Переговорку бронируют интервалами [start, end) в минутах
// (полуоткрытый: end не входит, поэтому [0,60) и [60,90) не пересекаются).
//
// Требования:
//   1. TryBook(start, end) — true и бронь добавлена, если интервал не
//      пересекается ни с одной существующей; иначе false и ничего не меняется.
//      start >= end -> ArgumentException.
//   2. Cancel(start, end) — снимает бронь ровно с такими границами;
//      false, если такой нет.
//   3. NextFree(from, duration) — наименьшее s >= from, при котором
//      [s, s + duration) свободен. duration <= 0 -> ArgumentOutOfRangeException.
//   4. Bookings — брони по возрастанию начала.
//   5. TryBook — O(log n): проверяй только двух соседей, а не все брони.
//
// Подумай, прежде чем писать:
//   • Если брони не пересекаются и упорядочены по началу, то они упорядочены
//     и по концу. С какими бронями вообще может пересечься новая?
//   • Как в SortedSet найти «ближайший слева» и «ближайший справа»?
//     (GetViewBetween + Max / Min; сам по себе Floor/Ceiling в BCL нет.)
//   • Что произойдёт, если компаратор сравнивает только Start, а у двух
//     разных броней Start одинаковый? (Это и есть пересечение: вторую
//     не добавляем.)
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task145_"
// ============================================================================

public readonly record struct Booking(int Start, int End);

public sealed class BookingCalendar
{
    public IReadOnlyList<Booking> Bookings => throw new NotImplementedException();

    public bool TryBook(int start, int end) => throw new NotImplementedException();

    public bool Cancel(int start, int end) => throw new NotImplementedException();

    public int NextFree(int from, int duration) => throw new NotImplementedException();
}
