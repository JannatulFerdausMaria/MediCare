using MediCare.Entities;
using MediCare.Facade.Implementation;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Tests;

/// <summary>Waitlist (FR-18, BR-04, TC-05).</summary>
[Collection("Database")]
public class WaitlistTests(TestDatabase db)
{
    private readonly DateTime _day = DateTime.Today.AddDays(3);

    private Task<WaitlistResult> JoinAsync(int patient, int assignment, int days = 1)
        => db.RunAsync<IAppointmentWaitlistFacade, WaitlistResult>(f => f.JoinAsync(patient, assignment, _day, _day.AddDays(days - 1)));

    private async Task<WaitlistItem> MineAsync(int patient)
        => (await db.RunAsync<IAppointmentWaitlistFacade, List<WaitlistItem>>(f => f.SearchAsync(patient, null, null))).First();

    private Task<AppointmentResult> CancelAsync(Appointment a)
        => db.RunAsync<IAppointmentFacade, AppointmentResult>(f => f.CancelAsync(a.AppointmentId, "test", null, null));

    private async Task<(int Assignment, Appointment Booked)> FullDoctorAsync()
    {
        var assignment = await db.NewDoctorAsync();
        var slot = (await db.SlotsAsync(assignment, _day)).Single();
        return (assignment, await db.BookAsync(await db.NewPatientAsync(), slot.ScheduleSlotId));
    }

    [Fact]
    public async Task Cannot_join_while_the_doctor_has_a_free_slot()
    {
        var result = await JoinAsync(await db.NewPatientAsync(), await db.NewDoctorAsync());

        Assert.False(result.Success);
        Assert.Contains("free time", result.Error);
    }

    [Fact]
    public async Task Cannot_join_twice()
    {
        var (assignment, _) = await FullDoctorAsync();
        var patient = await db.NewPatientAsync();

        Assert.True((await JoinAsync(patient, assignment)).Success);
        Assert.False((await JoinAsync(patient, assignment)).Success);
    }

    [Fact]
    public async Task Cancelled_slot_is_held_for_the_first_patient_in_the_line()
    {
        var (assignment, booked) = await FullDoctorAsync();
        var first = await db.NewPatientAsync();
        var second = await db.NewPatientAsync();
        Assert.True((await JoinAsync(first, assignment)).Success);
        Assert.True((await JoinAsync(second, assignment)).Success);
        Assert.Equal(2, (await MineAsync(second)).Position);

        Assert.True((await CancelAsync(booked)).Success);

        var offer = await MineAsync(first);
        Assert.Equal(WaitlistStatus.Notified, offer.Status);
        Assert.True(offer.HasOpenOffer);
        Assert.Equal(booked.ScheduleSlotId, offer.Offer!.ScheduleSlotId);
        Assert.InRange(offer.Entry.ResponseDeadline!.Value, DateTime.Now.AddMinutes(13), DateTime.Now.AddMinutes(16));
        Assert.Equal(WaitlistStatus.Waiting, (await MineAsync(second)).Status);

        // Nobody else can take it while it is held.
        Assert.False((await db.HoldAsync(await db.NewPatientAsync(), booked.ScheduleSlotId)).Success);
    }

    [Fact]
    public async Task Accepted_offer_is_a_confirmed_appointment()
    {
        var (assignment, booked) = await FullDoctorAsync();
        var patient = await db.NewPatientAsync();
        await JoinAsync(patient, assignment);
        await CancelAsync(booked);

        var id = (await MineAsync(patient)).Entry.AppointmentWaitlistId;
        var other = await db.NewPatientAsync();
        Assert.False((await db.RunAsync<IAppointmentWaitlistFacade, AppointmentResult>(f => f.AcceptAsync(id, null, other))).Success);

        var result = await db.RunAsync<IAppointmentWaitlistFacade, AppointmentResult>(f => f.AcceptAsync(id, null, patient));

        Assert.True(result.Success, result.Error);
        Assert.Equal(AppointmentStatus.Confirmed, result.Appointment!.Status);
        Assert.Equal(WaitlistStatus.Booked, (await MineAsync(patient)).Status);
    }

    [Fact]
    public async Task Declined_offer_goes_to_the_next_patient()
    {
        var (assignment, booked) = await FullDoctorAsync();
        var first = await db.NewPatientAsync();
        var second = await db.NewPatientAsync();
        await JoinAsync(first, assignment);
        await JoinAsync(second, assignment);
        await CancelAsync(booked);

        var id = (await MineAsync(first)).Entry.AppointmentWaitlistId;
        Assert.True((await db.RunAsync<IAppointmentWaitlistFacade, WaitlistResult>(f => f.LeaveAsync(id, null, first))).Success);

        Assert.Contains((await MineAsync(first)).Status, new[] { WaitlistStatus.Declined, WaitlistStatus.Cancelled });
        Assert.True((await MineAsync(second)).HasOpenOffer);
    }

    [Fact]
    public async Task Unanswered_offer_goes_to_the_next_patient()
    {
        var (assignment, booked) = await FullDoctorAsync();
        var first = await db.NewPatientAsync();
        var second = await db.NewPatientAsync();
        await JoinAsync(first, assignment);
        await JoinAsync(second, assignment);
        await CancelAsync(booked);

        // The response time is over.
        await db.DbAsync(x => x.Appointments.Where(a => a.PatientId == first)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.ExpiresAt, DateTime.Now.AddMinutes(-1))));
        await db.RunAsync<IAppointmentFacade, int>(f => f.ExpireOverdueHoldsAsync());

        Assert.Equal(WaitlistStatus.Expired, (await MineAsync(first)).Status);
        Assert.True((await MineAsync(second)).HasOpenOffer);
    }

    [Fact]
    public async Task Rescheduled_appointment_frees_its_slot_for_the_waitlist()
    {
        var (assignment, booked) = await FullDoctorAsync();
        var patient = await db.NewPatientAsync();
        await JoinAsync(patient, assignment);

        var other = (await db.SlotsAsync(assignment, _day.AddDays(1))).Single();
        var moved = await db.RunAsync<IAppointmentFacade, AppointmentResult>(
            f => f.RescheduleAsync(booked.AppointmentId, other.ScheduleSlotId, null, null));

        Assert.True(moved.Success, moved.Error);
        Assert.Equal(booked.ScheduleSlotId, (await MineAsync(patient)).Offer!.ScheduleSlotId);
    }

    [Fact]
    public async Task Parallel_runs_never_offer_one_slot_twice()
    {
        var (assignment, booked) = await FullDoctorAsync();

        for (var i = 0; i < 4; i++)
        {
            await JoinAsync(await db.NewPatientAsync(), assignment);
        }

        await db.DbAsync(x => x.Appointments.Where(a => a.AppointmentId == booked.AppointmentId)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.Status, AppointmentStatus.Cancelled).SetProperty(a => a.IsSlotReserved, false)));

        await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => db.RunAsync<IAppointmentFacade, int>(f => f.ProcessWaitlistAsync())));

        var active = await db.DbAsync(x => x.Appointments.CountAsync(a => a.ScheduleSlotId == booked.ScheduleSlotId && a.IsSlotReserved));
        Assert.Equal(1, active);
    }

    [Fact]
    public async Task Offer_sends_one_sms()
    {
        var (assignment, booked) = await FullDoctorAsync();
        var patient = await db.NewPatientAsync();
        await JoinAsync(patient, assignment);

        var code = NotificationType.TemplateCode(NotificationType.WaitlistOffer, NotificationChannel.Sms);
        await db.DbAsync(async x =>
        {
            if (!await x.Set<NotificationTemplate>().AnyAsync(t => t.TemplateCode == code))
            {
                x.Add(NotificationDefaultTemplates.ToEntity(NotificationDefaultTemplates.Find(code)!, DateTime.Now));
                await x.SaveChangesAsync();
            }
            return true;
        });
        await CancelAsync(booked);

        await db.RunAsync<INotificationFacade, NotificationJobResult>(f => f.RunJobAsync(default));
        await db.RunAsync<INotificationFacade, NotificationJobResult>(f => f.RunJobAsync(default));

        var sms = await db.DbAsync(x => x.Notifications.Where(n => n.PatientId == patient).ToListAsync());
        Assert.Equal(NotificationType.WaitlistOffer, Assert.Single(sms).NotificationType);
        Assert.Equal(NotificationStatus.Sent, sms[0].Status);
    }

    [Fact]
    public void Status_words_follow_the_database_check_constraint()
    {
        var map = new WaitlistStatusMap(new[] { "Waiting", "Offered", "Accepted", "Expired", "Cancelled" });

        Assert.Equal("Offered", map.ToDb(WaitlistStatus.Notified));
        Assert.Equal("Accepted", map.ToDb(WaitlistStatus.Booked));
        Assert.Equal("Cancelled", map.ToDb(WaitlistStatus.Declined));
        Assert.Equal(WaitlistStatus.Notified, map.FromDb("Offered"));
        Assert.Equal(WaitlistStatus.Cancelled, map.FromDb("Cancelled"));
    }
}
