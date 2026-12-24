namespace Tasks.InterviewTasks.Task131_AppointmentBooking;

// ============================================================================
// Задача 131: запись к врачу
// ============================================================================
//
// Контекст. Пациент записывается к врачу на приём. Врач принимает по
// будням с 09:00 до 18:00 (UTC), слоты кратны 30 минутам.
//
// Требования (BookAsync):
//   1. duration — положительное, кратное 30 минутам, не больше 2 часов.
//      start — ровно на границе 30 минут (:00 или :30, без секунд).
//      Иначе InvalidSlot.
//   2. start должен быть строго позже «сейчас» (TimeProvider). Иначе InPast.
//   3. Приём целиком внутри рабочего дня: будни, начало не раньше 09:00,
//      конец не позже 18:00, в пределах одних суток. Иначе OutsideWorkingHours.
//   4. Приёмы одного врача не пересекаются. Конец одного и начало другого
//      в одну минуту — не пересечение. Иначе Overlap.
//   5. Порядок проверок: 1, 2, 3, 4. Хранилище вызывается только для п. 4.
//      Для успешной записи создаётся приём с новым Guid и AddAsync.
//
// Требования (CancelAsync):
//   6. Приёма нет или он принадлежит другому пациенту -> NotFound
//      (чужие записи не раскрываем).
//   7. До начала осталось меньше 2 часов (или приём уже начался) -> TooLate.
//   8. Иначе приём удаляется (RemoveAsync) -> Cancelled.
//
// Подумай, прежде чем писать:
//   • Какие вопросы задать интервьюеру? (Часовые пояса? Отпуск врача?
//     Повторяющиеся приёмы? Лист ожидания?)
//   • Два пациента записываются на один слот одновременно. Как не
//     допустить двойную запись? (В БД: ограничение-исключение по диапазону
//     времени или блокировка строки врача на день.)
//   • Почему «конец = начало следующего» — не пересечение?
//
// Проверка:  dotnet test --filter "FullyQualifiedName~Task131_"
//
// Подсказки, если застрянешь (читай по одной):
//   1. Все проверки до п. 4 — чистые вычисления над start, duration и now.
//   2. Пересечение отрезков: a.Start < b.End && b.Start < a.End.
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
    public AppointmentBooking(IAppointmentStore store, TimeProvider timeProvider)
    {
        throw new NotImplementedException();
    }

    public Task<BookingResult> BookAsync(
        long doctorId,
        long patientId,
        DateTimeOffset start,
        TimeSpan duration,
        CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<CancelStatus> CancelAsync(Guid appointmentId, long patientId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}
