using Tasks.InterviewTasks.Task131_AppointmentBooking;
using Tasks.Tests.Infrastructure;

namespace Tasks.Tests;

public class Task131_AppointmentBookingTests
{
    private sealed class FakeStore : IAppointmentStore
    {
        public readonly List<Appointment> Items = [];
        public int DayCalls;

        public Task<IReadOnlyList<Appointment>> GetForDayAsync(long doctorId, DateOnly dayUtc, CancellationToken ct)
        {
            DayCalls++;
            IReadOnlyList<Appointment> result = Items
                .Where(a => a.DoctorId == doctorId && DateOnly.FromDateTime(a.Start.UtcDateTime) == dayUtc)
                .ToList();
            return Task.FromResult(result);
        }

        public Task<Appointment?> GetAsync(Guid id, CancellationToken ct) =>
            Task.FromResult(Items.FirstOrDefault(a => a.Id == id));

        public Task AddAsync(Appointment appointment, CancellationToken ct)
        {
            Items.Add(appointment);
            return Task.CompletedTask;
        }

        public Task RemoveAsync(Guid id, CancellationToken ct)
        {
            Items.RemoveAll(a => a.Id == id);
            return Task.CompletedTask;
        }
    }

    private readonly FakeStore _store = new();
    private readonly ManualTimeProvider _time = new(); // 2026-01-01 (четверг) 00:00 UTC

    private AppointmentBooking Create() => new(_store, _time);

    // 2026-01-05 — понедельник
    private static DateTimeOffset Monday(int hour, int minute = 0) =>
        new(2026, 1, 5, hour, minute, 0, TimeSpan.Zero);

    private static readonly TimeSpan Half = TimeSpan.FromMinutes(30);

    [Fact(Timeout = 10_000)]
    public async Task Books_FreeSlot()
    {
        var result = await Create().BookAsync(7, 100, Monday(10), Half);

        Assert.Equal(BookingStatus.Booked, result.Status);
        var saved = Assert.Single(_store.Items);
        Assert.Equal(result.Appointment, saved);
        Assert.Equal(7, saved.DoctorId);
        Assert.Equal(100, saved.PatientId);
        Assert.NotEqual(Guid.Empty, saved.Id);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-30)]
    [InlineData(45)]
    [InlineData(150)]
    public async Task BadDuration_InvalidSlot(int minutes)
    {
        var result = await Create().BookAsync(7, 100, Monday(10), TimeSpan.FromMinutes(minutes));

        Assert.Equal(BookingStatus.InvalidSlot, result.Status);
        Assert.Equal(0, _store.DayCalls);
    }

    [Theory]
    [InlineData(10, 15)]
    [InlineData(10, 1)]
    public async Task NotOnGrid_InvalidSlot(int hour, int minute)
    {
        var result = await Create().BookAsync(7, 100, Monday(hour, minute), Half);

        Assert.Equal(BookingStatus.InvalidSlot, result.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task Seconds_InvalidSlot()
    {
        var result = await Create().BookAsync(7, 100, Monday(10).AddSeconds(5), Half);

        Assert.Equal(BookingStatus.InvalidSlot, result.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task InPast_AndExactlyNow_Rejected()
    {
        _time.Advance(TimeSpan.FromDays(10)); // 2026-01-11, воскресенье, 00:00

        var past = await Create().BookAsync(7, 100, Monday(10), Half);
        var now = await Create().BookAsync(7, 100, _time.GetUtcNow(), Half);

        Assert.Equal(BookingStatus.InPast, past.Status);
        Assert.Equal(BookingStatus.InPast, now.Status);
    }

    [Theory]
    [InlineData(8, 30, 30)]   // до начала дня
    [InlineData(17, 30, 60)]  // конец в 18:30
    [InlineData(23, 30, 60)]  // переходит на следующие сутки
    public async Task OutsideHours_Rejected(int hour, int minute, int minutes)
    {
        var result = await Create().BookAsync(7, 100, Monday(hour, minute), TimeSpan.FromMinutes(minutes));

        Assert.Equal(BookingStatus.OutsideWorkingHours, result.Status);
        Assert.Equal(0, _store.DayCalls);
    }

    [Fact(Timeout = 10_000)]
    public async Task Weekend_Rejected()
    {
        var saturday = new DateTimeOffset(2026, 1, 3, 10, 0, 0, TimeSpan.Zero);

        var result = await Create().BookAsync(7, 100, saturday, Half);

        Assert.Equal(BookingStatus.OutsideWorkingHours, result.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task BoundaryTimes_AreAllowed()
    {
        var first = await Create().BookAsync(7, 100, Monday(9), Half);
        var last = await Create().BookAsync(7, 100, Monday(17, 30), Half);

        Assert.Equal(BookingStatus.Booked, first.Status);
        Assert.Equal(BookingStatus.Booked, last.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task OffsetIsConvertedToUtc()
    {
        // 12:00+03:00 = 09:00 UTC — рабочее время; 09:00+03:00 = 06:00 UTC — нет.
        var ok = await Create().BookAsync(7, 100, new DateTimeOffset(2026, 1, 5, 12, 0, 0, TimeSpan.FromHours(3)), Half);
        var early = await Create().BookAsync(7, 101, new DateTimeOffset(2026, 1, 5, 9, 0, 0, TimeSpan.FromHours(3)), Half);

        Assert.Equal(BookingStatus.Booked, ok.Status);
        Assert.Equal(BookingStatus.OutsideWorkingHours, early.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task Overlap_Rejected_ButAdjacentIsFine()
    {
        var service = Create();
        await service.BookAsync(7, 100, Monday(10), TimeSpan.FromHours(1)); // 10:00-11:00

        var inside = await service.BookAsync(7, 101, Monday(10, 30), Half);
        var enclosing = await service.BookAsync(7, 102, Monday(9, 30), TimeSpan.FromHours(2));
        var before = await service.BookAsync(7, 103, Monday(9, 30), Half);   // 9:30-10:00
        var after = await service.BookAsync(7, 104, Monday(11), Half);       // 11:00-11:30

        Assert.Equal(BookingStatus.Overlap, inside.Status);
        Assert.Equal(BookingStatus.Overlap, enclosing.Status);
        Assert.Equal(BookingStatus.Booked, before.Status);
        Assert.Equal(BookingStatus.Booked, after.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task OtherDoctor_SameTime_IsFine()
    {
        var service = Create();
        await service.BookAsync(7, 100, Monday(10), Half);

        var other = await service.BookAsync(8, 101, Monday(10), Half);

        Assert.Equal(BookingStatus.Booked, other.Status);
    }

    [Fact(Timeout = 10_000)]
    public async Task Cancel_Works_AndIsRestrictedToOwner()
    {
        var service = Create();
        var booked = (await service.BookAsync(7, 100, Monday(10), Half)).Appointment!;

        Assert.Equal(CancelStatus.NotFound, await service.CancelAsync(booked.Id, 999));
        Assert.Single(_store.Items);
        Assert.Equal(CancelStatus.NotFound, await service.CancelAsync(Guid.NewGuid(), 100));

        Assert.Equal(CancelStatus.Cancelled, await service.CancelAsync(booked.Id, 100));
        Assert.Empty(_store.Items);
    }

    [Fact(Timeout = 10_000)]
    public async Task Cancel_LessThanTwoHoursBefore_TooLate()
    {
        var service = Create();
        var booked = (await service.BookAsync(7, 100, Monday(10), Half)).Appointment!;

        _time.Advance(booked.Start - _time.GetUtcNow() - TimeSpan.FromMinutes(119));
        Assert.Equal(CancelStatus.TooLate, await service.CancelAsync(booked.Id, 100));
        Assert.Single(_store.Items);

        _time.Advance(TimeSpan.FromMinutes(-1)); // ровно за 2 часа
        Assert.Equal(CancelStatus.Cancelled, await service.CancelAsync(booked.Id, 100));
    }
}
