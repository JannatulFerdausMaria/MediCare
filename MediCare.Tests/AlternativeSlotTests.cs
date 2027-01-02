using MediCare.Facade.Implementation;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;

namespace MediCare.Tests;

/// <summary>Ranking of other free times (FR-20, BR-06, TC-07). No database needed.</summary>
public class SlotRankerTests
{
    private static readonly DateTime Wanted = DateTime.Today.AddDays(5).AddHours(10);

    private static AlternativeSlot Slot(int doctor, double hoursLater, bool sameDoctor, bool sameBranch = true, int load = 0, int booked = 0)
    {
        var at = Wanted.AddHours(hoursLater);
        return new AlternativeSlot
        {
            DoctorId = doctor, DoctorName = $"Dr {doctor}", SameDoctor = sameDoctor, SameBranch = sameBranch, DayLoadPercent = load,
            Slot = new BookableSlot { Date = at.Date, StartTime = at.TimeOfDay, EndTime = at.TimeOfDay, Capacity = 1, Booked = booked }
        };
    }

    [Fact]
    public void Closest_time_of_the_same_doctor_is_first()
    {
        var ranked = SlotRanker.Rank(new[] { Slot(1, 5, true), Slot(2, 1, false), Slot(1, 2, true) }, Wanted, 80);

        Assert.Equal(2, ranked[0].Score);
        Assert.True(ranked[0].SameDoctor);
        Assert.False(ranked[2].SameDoctor);
    }

    [Fact]
    public void Same_branch_is_before_another_branch()
    {
        var ranked = SlotRanker.Rank(new[] { Slot(2, 1, false, sameBranch: false), Slot(3, 1, false) }, Wanted, 80);
        Assert.Equal(3, ranked[0].DoctorId);
    }

    [Fact]
    public void Busy_doctor_goes_down()
    {
        var ranked = SlotRanker.Rank(new[] { Slot(2, 1, false, load: 90), Slot(3, 3, false, load: 20) }, Wanted, 80);

        Assert.Equal(3, ranked[0].DoctorId);
        Assert.True(ranked[1].IsBusyDay);
    }

    [Fact]
    public void Full_slots_are_left_out_and_one_doctor_cannot_fill_the_list()
    {
        var slots = Enumerable.Range(1, 8).Select(h => Slot(1, h, true)).Append(Slot(2, 1, false)).Append(Slot(3, 1, false, booked: 1));
        var ranked = SlotRanker.Rank(slots, Wanted, 80);

        Assert.Equal(3, ranked.Count(s => s.DoctorId == 1));
        Assert.Contains(ranked, s => s.DoctorId == 2);
        Assert.DoesNotContain(ranked, s => s.DoctorId == 3);
    }
}

[Collection("Database")]
public class AlternativeSlotDatabaseTests(TestDatabase db)
{
    [Fact]
    public async Task Full_slot_gives_other_times_of_the_same_doctor_and_department()
    {
        var day = DateTime.Today.AddDays(4);
        var assignment = await db.NewDoctorAsync(slotsPerDay: 2);
        await db.NewDoctorAsync();
        var slots = await db.SlotsAsync(assignment, day);
        await db.BookAsync(await db.NewPatientAsync(), slots[0].ScheduleSlotId);

        var list = await db.RunAsync<ISlotSuggestionFacade, List<AlternativeSlot>>(
            f => f.GetAlternativesAsync(assignment, day.AddHours(10), null));

        Assert.Equal(slots[1].ScheduleSlotId, list[0].Slot.ScheduleSlotId);
        Assert.Contains(list, s => !s.SameDoctor);
        Assert.DoesNotContain(list, s => s.Slot.ScheduleSlotId == slots[0].ScheduleSlotId);
    }
}
