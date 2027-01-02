using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Ranks alternative slots (FR-20, BR-06). Plain C#, no database and no AI, so it is easy to test.
/// Score = hours away from the wanted time
///       + 0 (same doctor) / 6 (same doctor, other branch) / 24 (other doctor, same branch) / 48 (other branch)
///       + 24 when the doctor's day is almost full.
/// </summary>
public static class SlotRanker
{
    // Booked places of the day as a percent of all open places.
    public static int DayLoadPercent(IEnumerable<BookableSlot> slotsOfDay)
    {
        var open = slotsOfDay.Where(s => !s.IsBlocked).ToList();
        var capacity = open.Sum(s => (int)s.Capacity);

        return capacity == 0 ? 0 : (int)Math.Round(open.Sum(s => Math.Min(s.Booked, s.Capacity)) * 100m / capacity);
    }

    public static double Score(AlternativeSlot slot, DateTime wantedAt)
    {
        var score = Math.Abs((slot.StartsAt - wantedAt).TotalHours);

        if (slot.SameDoctor)
        {
            score += slot.SameBranch ? 0 : AlternativeSlotRules.SameDoctorOtherBranch;
        }
        else
        {
            score += slot.SameBranch
                ? AlternativeSlotRules.OtherDoctorSameBranch
                : AlternativeSlotRules.OtherDoctorOtherBranch;
        }

        if (slot.IsBusyDay)
        {
            score += AlternativeSlotRules.BusyDoctor;
        }

        return score;
    }

    // Best first. Full, blocked and past slots are never returned.
    public static List<AlternativeSlot> Rank(IEnumerable<AlternativeSlot> candidates, DateTime wantedAt, int busyPercent,
                                             int take = AlternativeSlotRules.MaxResults,
                                             int perDoctor = AlternativeSlotRules.MaxPerDoctor)
    {
        var list = candidates.Where(c => c.Slot.CanBook).ToList();

        foreach (var c in list)
        {
            c.IsBusyDay = c.DayLoadPercent >= busyPercent;
            c.Score = Score(c, wantedAt);
        }

        var result = new List<AlternativeSlot>();
        var perDoctorCount = new Dictionary<int, int>();

        foreach (var c in list.OrderBy(c => c.Score).ThenByDescending(c => c.SameDoctor).ThenBy(c => c.StartsAt).ThenBy(c => c.DoctorName))
        {
            perDoctorCount.TryGetValue(c.DoctorId, out var count);

            if (count >= perDoctor) continue;

            perDoctorCount[c.DoctorId] = count + 1;
            result.Add(c);

            if (result.Count >= take) break;
        }

        return result;
    }
}
