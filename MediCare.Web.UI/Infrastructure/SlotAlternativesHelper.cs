using MediCare.Facade.Interface;
using MediCare.Framework;
using MediCare.Web.UI.Models;

namespace MediCare.Web.UI.Infrastructure;

/// <summary>
/// Task 26: builds the "This time is full" panel for the patient and the staff booking page.
/// </summary>
public static class SlotAlternativesHelper
{
    public static async Task<SlotAlternativesViewModel?> BuildAsync(
        AppointmentBookViewModel model, long? wantedSlotId, ISlotSuggestionFacade suggestions, ISystemSettingFacade settings,
        string bookUrl, string joinUrl, int? staffPatientId = null, Func<int?, bool>? canSeeBranch = null)
    {
        if (!wantedSlotId.HasValue || !model.AssignmentId.HasValue || model.Patient is null) return null;

        var wanted = model.Grid.Slots.FirstOrDefault(s => s.ScheduleSlotId == wantedSlotId.Value);

        // Free again (or not on this page): the normal green buttons are enough.
        if (wanted is null || wanted.CanBook || wanted.IsPast) return null;

        var wantedAt = wanted.Date.Date.Add(wanted.StartTime);
        var sameDay = model.Grid.Slots.Where(s => s.Date == wanted.Date).ToList();
        var maxDays = await settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead);

        return new SlotAlternativesViewModel
        {
            DoctorName = model.AssignmentName ?? "This doctor",
            WantedAt = wantedAt,
            AssignmentId = model.AssignmentId.Value,
            Items = await suggestions.GetAlternativesAsync(model.AssignmentId.Value, wantedAt, model.Patient.PatientId, canSeeBranch),
            BookUrl = bookUrl,
            JoinUrl = joinUrl,
            PatientId = staffPatientId,
            WaitlistEnabled = await settings.GetBoolAsync(SettingKeys.WaitlistEnabled),
            DayIsFull = !sameDay.Any(s => s.CanBook) && sameDay.Any(s => !s.IsBlocked && !s.IsPast),
            LastDate = DateTime.Today.AddDays(maxDays)
        };
    }

    // Full slots on the page become links that open the panel. {0} = slot id.
    public static string FullSlotUrl(string pageUrl, AppointmentBookViewModel model, int? staffPatientId = null)
        => $"{pageUrl}?assignmentId={model.AssignmentId}&fromDate={model.FromDate:yyyy-MM-dd}" +
           (staffPatientId.HasValue ? $"&patientId={staffPatientId}" : "") +
           "&wantedSlotId={0}#alternatives";
}
