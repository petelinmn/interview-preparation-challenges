namespace Tasks.Task44_DateTime.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 44. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// DateTime — дата и время без часового пояса плюс Kind (Local/Utc/Unspecified),
// и разные Kind легко перепутать. DateTimeOffset хранит момент вместе со
// смещением от UTC — подходит для метки "когда произошло". DateOnly — только
// дата: для дней рождения и сроков, где времени нет.
//
// DateTime.Now зависит от компьютера и часового пояса и не даёт повторить
// тест. Время передают параметром или берут из TimeProvider.
//
// TimeSpan.Hours — часовая компонента (0..23), TotalHours — всего часов (дробное).
// Для "26h 05m" берём (int)TotalHours, а не Hours.
//
// Возраст: разница лет минус один, если день рождения в этом году ещё не
// наступил. 29 февраля в невисокосный год AddYears сдвигает на 28 февраля.
//
// AddMonths(1) для 31 января даёт 28/29 февраля (день обрезается до конца
// месяца), а не 3 марта.
// ============================================================================

public static class DateHelpers
{
    public static int AgeOn(DateOnly birth, DateOnly today)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(birth, today);

        var age = today.Year - birth.Year;
        if (today < birth.AddYears(age)) age--;
        return age;
    }

    public static bool IsWeekend(DateOnly date) =>
        date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;

    public static DateOnly NextBusinessDay(DateOnly date)
    {
        do
        {
            date = date.AddDays(1);
        }
        while (IsWeekend(date));

        return date;
    }

    public static DateOnly LastDayOfMonth(int year, int month) =>
        new(year, month, DateTime.DaysInMonth(year, month));

    public static string FormatDuration(TimeSpan span)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(span, TimeSpan.Zero);

        if (span.TotalHours >= 1) return $"{(int)span.TotalHours}h {span.Minutes:D2}m";
        if (span.TotalMinutes >= 1) return $"{span.Minutes}m {span.Seconds:D2}s";
        return $"{span.Seconds}s";
    }
}
