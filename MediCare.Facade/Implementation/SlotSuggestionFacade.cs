using MediCare.DataAccess.Interface;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// Collects the free slots of the same doctor and of the same department, and gives them to SlotRanker.
/// </summary>
public class SlotSuggestionFacade : ISlotSuggestionFacade
{
    private readonly IAppointmentFacade _appointments;
    private readonly IDoctorBranchDepartmentRepository _assignments;
    private readonly ISystemSettingFacade _settings;

    public SlotSuggestionFacade(
        IAppointmentFacade appointments,
        IDoctorBranchDepartmentRepository assignments,
        ISystemSettingFacade settings)
    {
        _appointments = appointments;
        _assignments = assignments;
        _settings = settings;
    }

    public async Task<List<AlternativeSlot>> GetAlternativesAsync(int doctorBranchDepartmentId, DateTime wantedAt,
                                                                  int? patientId, Func<int?, bool>? canSeeBranch = null)
    {
        var all = (await _assignments.GetAllAsync()).ToList();
        var wanted = all.FirstOrDefault(a => a.DoctorBranchDepartmentId == doctorBranchDepartmentId);

        if (wanted is null)
        {
            return new List<AlternativeSlot>();
        }

        var branchId = wanted.BranchDepartment?.BranchId;
        var departmentId = wanted.BranchDepartment?.DepartmentId;

        // Same doctor (any branch), then the same department: this branch first.
        var others = all
            .Where(a => a.IsActive && (a.Doctor?.IsActive ?? false) && a.BranchDepartment is not null)
            .Where(a => canSeeBranch is null || canSeeBranch(a.BranchDepartment!.BranchId))
            .Where(a => a.DoctorId == wanted.DoctorId || a.BranchDepartment!.DepartmentId == departmentId)
            .OrderByDescending(a => a.DoctorId == wanted.DoctorId)
            .ThenByDescending(a => a.BranchDepartment!.BranchId == branchId)
            .ThenBy(a => a.Doctor!.FullName)
            .Take(AlternativeSlotRules.MaxDoctors)
            .ToList();

        var today = DateTime.Today;
        var lastDay = today.AddDays(await _settings.GetIntAsync(SettingKeys.AppointmentMaxBookingDaysAhead));
        var from = wantedAt.Date.AddDays(-AlternativeSlotRules.DaysBefore);
        if (from < today) from = today;
        var to = wantedAt.Date.AddDays(AlternativeSlotRules.DaysAfter);
        if (to > lastDay) to = lastDay;

        if (to < from)
        {
            return new List<AlternativeSlot>();
        }

        var candidates = new List<AlternativeSlot>();

        foreach (var a in others)
        {
            var slots = await _appointments.GetBookableSlotsAsync(a.DoctorBranchDepartmentId, from, (to - from).Days + 1);

            foreach (var day in slots.GroupBy(s => s.Date))
            {
                var load = SlotRanker.DayLoadPercent(day);

                candidates.AddRange(day.Where(s => s.CanBook).Select(s => new AlternativeSlot
                {
                    AssignmentId = a.DoctorBranchDepartmentId,
                    DoctorId = a.DoctorId,
                    DoctorName = a.Doctor!.FullName,
                    BranchName = a.BranchDepartment!.Branch?.BranchName ?? "",
                    DepartmentName = a.BranchDepartment.Department?.DepartmentName ?? "",
                    Fee = a.Doctor.ConsultationFee,
                    Slot = s,
                    SameDoctor = a.DoctorId == wanted.DoctorId,
                    SameBranch = a.BranchDepartment.BranchId == branchId,
                    DayLoadPercent = load
                }));
            }
        }

        if (patientId.HasValue && candidates.Count > 0)
        {
            var own = (await _appointments.SearchAsync(patientId, null, null, null))
                .Where(x => AppointmentStatus.Active.Contains(x.Status))
                .Select(x => x.ScheduleSlot)
                .ToList();

            candidates.RemoveAll(c => own.Any(o => o.SlotDate.Date == c.Slot.Date.Date &&
                                                   o.StartTime < c.Slot.EndTime && c.Slot.StartTime < o.EndTime));
        }

        return SlotRanker.Rank(candidates, wantedAt, await _settings.GetIntAsync(SettingKeys.BusyDoctorPercent));
    }
}
