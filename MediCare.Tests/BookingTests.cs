using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Tests;

/// <summary>Booking rules (BR-01, BR-03, BR-05, TC-02, TC-04, TC-06).</summary>
[Collection("Database")]
public class BookingTests(TestDatabase db)
{
    private readonly DateTime _day = DateTime.Today.AddDays(3);

    private Task<AppointmentResult> MoveAsync(long id, long slotId, int? patient)
        => db.RunAsync<IAppointmentFacade, AppointmentResult>(f => f.RescheduleAsync(id, slotId, null, patient));

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task Parallel_bookings_never_pass_the_capacity(short capacity)
    {
        var slot = (await db.SlotsAsync(await db.NewDoctorAsync(capacity: capacity), _day)).Single();
        var patients = new List<int>();
        for (var i = 0; i < 10; i++) patients.Add(await db.NewPatientAsync());

        var results = await Task.WhenAll(patients.Select(p => db.HoldAsync(p, slot.ScheduleSlotId)));

        Assert.Equal(capacity, results.Count(r => r.Success));
        Assert.Equal(capacity, await db.DbAsync(x => x.Appointments.CountAsync(a => a.ScheduleSlotId == slot.ScheduleSlotId)));
    }

    [Fact]
    public async Task Patient_cannot_have_two_appointments_at_the_same_time()
    {
        var patient = await db.NewPatientAsync();
        var first = (await db.SlotsAsync(await db.NewDoctorAsync(), _day)).Single();
        var second = (await db.SlotsAsync(await db.NewDoctorAsync(), _day)).Single();
        await db.BookAsync(patient, first.ScheduleSlotId);

        Assert.False((await db.HoldAsync(patient, second.ScheduleSlotId)).Success);
    }

    [Fact]
    public async Task Hold_that_is_not_confirmed_expires_and_frees_the_slot()
    {
        var slot = (await db.SlotsAsync(await db.NewDoctorAsync(), _day)).Single();
        var held = await db.HoldAsync(await db.NewPatientAsync(), slot.ScheduleSlotId);
        await db.DbAsync(x => x.Appointments.Where(a => a.AppointmentId == held.Appointment!.AppointmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.ExpiresAt, DateTime.Now.AddMinutes(-1))));

        Assert.True((await db.HoldAsync(await db.NewPatientAsync(), slot.ScheduleSlotId)).Success);
        Assert.Equal(AppointmentStatus.Expired,
            (await db.DbAsync(x => x.Appointments.SingleAsync(a => a.AppointmentId == held.Appointment!.AppointmentId))).Status);
    }

    [Fact]
    public async Task Failed_reschedule_leaves_the_old_appointment_unchanged()
    {
        var slots = await db.SlotsAsync(await db.NewDoctorAsync(slotsPerDay: 2), _day);
        var patient = await db.NewPatientAsync();
        var mine = await db.BookAsync(patient, slots[0].ScheduleSlotId);
        await db.BookAsync(await db.NewPatientAsync(), slots[1].ScheduleSlotId);

        Assert.False((await MoveAsync(mine.AppointmentId, slots[1].ScheduleSlotId, patient)).Success);

        var after = await db.DbAsync(x => x.Appointments.SingleAsync(a => a.AppointmentId == mine.AppointmentId));
        Assert.Equal(slots[0].ScheduleSlotId, after.ScheduleSlotId);
        Assert.Equal(AppointmentStatus.Confirmed, after.Status);
    }

    [Fact]
    public async Task Patient_can_move_twice_then_only_reception()
    {
        var slots = await db.SlotsAsync(await db.NewDoctorAsync(slotsPerDay: 4), _day);
        var patient = await db.NewPatientAsync();
        var mine = await db.BookAsync(patient, slots[0].ScheduleSlotId);

        Assert.True((await MoveAsync(mine.AppointmentId, slots[1].ScheduleSlotId, patient)).Success);
        Assert.True((await MoveAsync(mine.AppointmentId, slots[2].ScheduleSlotId, patient)).Success);
        Assert.False((await MoveAsync(mine.AppointmentId, slots[3].ScheduleSlotId, patient)).Success);
        Assert.True((await MoveAsync(mine.AppointmentId, slots[3].ScheduleSlotId, null)).Success);
    }
}

/// <summary>No-show, follow-up fee, leave over appointments (BR-02, BR-07, BR-08, TC-03, TC-09).</summary>
[Collection("Database")]
public class AppointmentPolicyTests(TestDatabase db)
{
    private async Task<(int Assignment, int Patient, Appointment Appointment)> BookedAsync(int inDays = 3, decimal fee = 1000)
    {
        var assignment = await db.NewDoctorAsync(fee: fee);
        var patient = await db.NewPatientAsync();
        var slot = (await db.SlotsAsync(assignment, DateTime.Today.AddDays(inDays))).Single();
        return (assignment, patient, await db.BookAsync(patient, slot.ScheduleSlotId));
    }

    private Task<int> MoveDateAsync(Appointment a, int daysAgo) => db.DbAsync(x => x.ScheduleSlots
        .Where(s => s.ScheduleSlotId == a.ScheduleSlotId)
        .ExecuteUpdateAsync(s => s.SetProperty(v => v.SlotDate, DateTime.Today.AddDays(-daysAgo))));

    private Task<AppointmentResult> NoShowAsync(Appointment a)
        => db.RunAsync<IAppointmentFacade, AppointmentResult>(f => f.MarkNoShowAsync(a.AppointmentId, null!));

    [Fact]
    public async Task No_show_only_after_the_time_and_waived_ones_are_not_counted()
    {
        var (_, patient, appointment) = await BookedAsync();
        Assert.False((await NoShowAsync(appointment)).Success);

        await MoveDateAsync(appointment, 1);
        var marked = await NoShowAsync(appointment);
        Assert.True(marked.Success, marked.Error);
        Assert.Equal(1, await db.RunAsync<IAppointmentFacade, int>(f => f.CountNoShowsAsync(patient)));

        Assert.True((await db.RunAsync<IAppointmentFacade, AppointmentResult>(
            f => f.WaiveNoShowAsync(appointment.AppointmentId, "emergency", null!))).Success);
        Assert.Equal(0, await db.RunAsync<IAppointmentFacade, int>(f => f.CountNoShowsAsync(patient)));
    }

    [Fact]
    public async Task Follow_up_visit_gets_the_reduced_fee()
    {
        var (assignment, patient, appointment) = await BookedAsync();
        await MoveDateAsync(appointment, 5);
        await db.DbAsync(x => x.Appointments.Where(a => a.AppointmentId == appointment.AppointmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, AppointmentStatus.Completed)));

        await db.SetAsync(SettingKeys.FollowUpFeeDays, "15");
        try
        {
            var slots = await db.SlotsAsync(assignment, DateTime.Today.AddDays(4), 20);
            var followUp = await db.HoldAsync(patient, slots.First(s => s.CanBook).ScheduleSlotId);
            var stranger = await db.HoldAsync(await db.NewPatientAsync(), slots.Where(s => s.CanBook).Skip(1).First().ScheduleSlotId);
            var late = await db.HoldAsync(patient, slots.Last(s => s.CanBook).ScheduleSlotId);

            Assert.Equal(500, followUp.Appointment!.ConsultationFee);
            Assert.Equal(1000, stranger.Appointment!.ConsultationFee);
            Assert.Equal(1000, late.Appointment!.ConsultationFee);
        }
        finally
        {
            await db.SetAsync(SettingKeys.FollowUpFeeDays, "0");
        }
    }

    [Fact]
    public async Task Leave_finds_the_booked_appointments_it_would_hit()
    {
        var (assignment, _, appointment) = await BookedAsync();
        var day = DateTime.Today.AddDays(3);
        var leave = new ScheduleException
        {
            DoctorBranchDepartmentId = assignment, ExceptionType = ScheduleExceptionTypes.FullDay, StartDate = day, EndDate = day.AddDays(2)
        };
        Task<List<Appointment>> Find() => db.RunAsync<IScheduleExceptionFacade, List<Appointment>>(f => f.GetBookedAppointmentsAsync(leave));

        Assert.Equal(appointment.AppointmentId, Assert.Single(await Find()).AppointmentId);

        leave.ExceptionType = ScheduleExceptionTypes.PartialDay;   // 2 PM - 4 PM, the appointment is at 10 AM
        leave.StartTime = TimeSpan.FromHours(14);
        leave.EndTime = TimeSpan.FromHours(16);
        Assert.Empty(await Find());
    }
}
