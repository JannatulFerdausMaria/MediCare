using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// Alternative slot suggestion (Task 26: FR-20, BR-06).
/// </summary>
public interface ISlotSuggestionFacade
{
    /// <summary>
    /// Free times close to the wanted time: same doctor first, then the same department.
    /// patientId: times that clash with the patient's own appointments are left out.
    /// canSeeBranch: staff screens pass their branch rule (null = every branch).
    /// </summary>
    Task<List<AlternativeSlot>> GetAlternativesAsync(int doctorBranchDepartmentId, DateTime wantedAt,
                                                     int? patientId, Func<int?, bool>? canSeeBranch = null);
}
