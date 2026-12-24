namespace Tasks.InterviewTasks.Task131_AppointmentBooking.Solution;

// ============================================================================
// РЕШЕНИЕ задачи 131. Не подглядывай, пока не попробуешь сам :)
// ============================================================================
//
// Вопросы интервьюеру:
//   • В каком часовом поясе рабочий день? Сейчас — UTC; у реальной клиники
//     расписание в локальном поясе, и переход на летнее время ломает
//     «кратно 30 минутам».
//   • Нужны ли перерывы, отпуска, разное расписание у врачей?
//
// Разбор. Сначала дешёвые проверки без ввода-вывода, и только потом поход
// в хранилище. Все вычисления делаем в UTC: start приводим к UtcDateTime,
// чтобы смещение (+03:00) не влияло на «будни» и «09:00».
//
// Пересечение. Два отрезка [a1, a2) и [b1, b2) пересекаются, если
// a1 < b2 и b1 < a2. Строгие неравенства дают то, что приёмы
// «встык» не конфликтуют.
//
// Гонка. GetForDayAsync + AddAsync — снова «проверить, потом записать».
// Настоящая защита — на стороне БД (EXCLUDE USING gist по tstzrange в
// PostgreSQL). Проверка в коде даёт понятный ответ в частом случае.
//
// Что обычно спрашивают дальше:
//   • Как показать свободные слоты на день?
//   • Как перенести приём одной операцией (отменить + записать)?
// ============================================================================

public sealed record Appointment(Guid Id, long DoctorId, long PatientId, DateTimeOffset Start, TimeSpan Duration)
{
    public DateTimeOffset End => Start + Duration;
}

public interface IAppointmentStore
{
    Task<IReadOnlyList<Appointment>> GetForDayAsync(long doctorId, DateOnly dayUtc, CancellationToken ct);
    Task<Appointment?> GetAsync(Guid id, CancellationToken ct);
    Task AddAsync(Appointment appointment, CancellationToken ct);
    Task RemoveAsync(Guid id, CancellationToken ct);
}

public enum BookingStatus
{
    Booked,
    InvalidSlot,
    InPast,
    OutsideWorkingHours,
    Overlap,
}

public sealed record BookingResult(BookingStatus Status, Appointment? Appointment = null);

public enum CancelStatus
{
    Cancelled,
    NotFound,
    TooLate,
}

public class AppointmentBooking
{
    private static readonly TimeSpan SlotLength = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan MaxDuration = TimeSpan.FromHours(2);
    private static readonly TimeSpan DayStart = TimeSpan.FromHours(9);
    private static readonly TimeSpan DayEnd = TimeSpan.FromHours(18);
    private static readonly TimeSpan CancelDeadline = TimeSpan.FromHours(2);

    private readonly IAppointmentStore _store;
    private readonly TimeProvider _timeProvider;

    public AppointmentBooking(IAppointmentStore store, TimeProvider timeProvider)
    {
        _store = store ?? throw new ArgumentNullException(nameof(store));
        _timeProvider = timeProvider ?? throw new ArgumentNullException(nameof(timeProvider));
    }

    public async Task<BookingResult> BookAsync(
        long doctorId,
        long patientId,
        DateTimeOffset start,
        TimeSpan duration,
        CancellationToken ct = default)
    {
        var startUtc = start.UtcDateTime;

        var validDuration = duration > TimeSpan.Zero
                            && duration <= MaxDuration
                            && duration.Ticks % SlotLength.Ticks == 0;
        var onGrid = startUtc.TimeOfDay.Ticks % SlotLength.Ticks == 0;
        if (!validDuration || !onGrid)
            return new BookingResult(BookingStatus.InvalidSlot);

        if (start <= _timeProvider.GetUtcNow())
            return new BookingResult(BookingStatus.InPast);

        var endUtc = startUtc + duration;
        var weekend = startUtc.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
        var sameDay = endUtc.Date == startUtc.Date || endUtc == startUtc.Date.AddDays(1);
        if (weekend || !sameDay || startUtc.TimeOfDay < DayStart || startUtc.TimeOfDay + duration > DayEnd)
            return new BookingResult(BookingStatus.OutsideWorkingHours);

        var existing = await _store.GetForDayAsync(doctorId, DateOnly.FromDateTime(startUtc), ct);
        var end = start + duration;
        if (existing.Any(a => a.Start < end && start < a.End))
            return new BookingResult(BookingStatus.Overlap);

        var appointment = new Appointment(Guid.NewGuid(), doctorId, patientId, start, duration);
        await _store.AddAsync(appointment, ct);
        return new BookingResult(BookingStatus.Booked, appointment);
    }

    public async Task<CancelStatus> CancelAsync(Guid appointmentId, long patientId, CancellationToken ct = default)
    {
        var appointment = await _store.GetAsync(appointmentId, ct);
        if (appointment is null || appointment.PatientId != patientId)
            return CancelStatus.NotFound;

        if (appointment.Start - _timeProvider.GetUtcNow() < CancelDeadline)
            return CancelStatus.TooLate;

        await _store.RemoveAsync(appointmentId, ct);
        return CancelStatus.Cancelled;
    }
}
