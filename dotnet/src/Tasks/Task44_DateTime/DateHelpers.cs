namespace Tasks.Task44_DateTime;

// ============================================================================
// Задача 44: даты и время — DateOnly, DayOfWeek, TimeSpan
// ============================================================================
//
// Ознакомительная задача: арифметика дат, DayOfWeek, TimeSpan, форматирование.
// "Сегодня" в методы передаётся параметром: так код тестируется (см. TimeProvider
// в задачах 3 и 19).
//
// Требования:
//   1. AgeOn(birth, today) — полных лет на дату today. birth > today ->
//      ArgumentOutOfRangeException.
//        AgeOn(2000-05-20, 2026-05-19) == 25;  AgeOn(2000-05-20, 2026-05-20) == 26
//   2. IsWeekend(date) — суббота или воскресенье.
//   3. NextBusinessDay(date) — ближайший рабочий день СТРОГО после date
//      (пятница -> понедельник). Праздники не учитываем.
//   4. LastDayOfMonth(year, month) — последний день месяца (високосные годы!).
//      Некорректный месяц -> ArgumentOutOfRangeException.
//   5. FormatDuration(span):
//        от часа:        "{часы}h {минуты:2 цифры}m"   1ч5м      -> "1h 05m"
//        от минуты:      "{минуты}m {секунды:2 цифры}s" 5м3с     -> "5m 03s"
//        меньше минуты:  "{секунды}s"                  45с       -> "45s"
//      Часы могут быть больше 24 (без суток). Отрицательное значение ->
//      ArgumentOutOfRangeException. Доли секунды отбрасываются.
//
// Подумай, прежде чем писать:
//   • Чем DateTime, DateTimeOffset и DateOnly отличаются? Что хранит Kind?
//   • Почему DateTime.Now в логике — плохая идея для тестов и серверов?
//   • Чем TimeSpan.TotalHours отличается от Hours?
//   • Что даёт AddMonths(1) для 31 января?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task44_"
// ============================================================================

public static class DateHelpers
{
    public static int AgeOn(DateOnly birth, DateOnly today) => throw new NotImplementedException();

    public static bool IsWeekend(DateOnly date) => throw new NotImplementedException();

    public static DateOnly NextBusinessDay(DateOnly date) => throw new NotImplementedException();

    public static DateOnly LastDayOfMonth(int year, int month) => throw new NotImplementedException();

    public static string FormatDuration(TimeSpan span) => throw new NotImplementedException();
}
