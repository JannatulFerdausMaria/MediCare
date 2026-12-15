namespace MediCare.Facade.Models;

/// <summary>
/// Task 22 (FR-03): kinds of records whose branch can be checked by id.
/// </summary>
public enum BranchRecord
{
    Branch,
    Assignment,          // DoctorBranchDepartment
    DoctorSchedule,
    ScheduleException,
    ScheduleSlot,
    Appointment,
    QueueToken,
    Consultation,
    Prescription,
    Invoice,
    Payment,
    Refund,
    BranchService
}

/// <summary>
/// Task 22 (FR-03): which branches the logged-in user may see and change.
///   System Administrator                  - all branches.
///   Branch Manager / Receptionist         - only their active UserBranch rows (none = nothing).
///   Doctor / Nurse / Accountant           - their UserBranch rows; when they have none, all branches
///                                           (same rule as the role dashboards). A doctor also keeps the
///                                           branches where they work (active doctor assignment).
/// </summary>
public class BranchScope
{
    public bool AllBranches { get; set; }
    public List<int> BranchIds { get; set; } = new();
    public List<string> BranchNames { get; set; } = new();

    // Branch Manager / Receptionist with no branch given yet.
    public bool HasNoBranch => !AllBranches && BranchIds.Count == 0;

    // null = all branches (handy for repository filters that take "null = no filter").
    public IReadOnlyCollection<int>? Branches => AllBranches ? null : BranchIds;

    public bool CanSee(int branchId) => AllBranches || BranchIds.Contains(branchId);

    public bool CanSee(int? branchId) => AllBranches || (branchId.HasValue && BranchIds.Contains(branchId.Value));

    public string BranchText => AllBranches ? "All branches" : HasNoBranch ? "No branch" : string.Join(", ", BranchNames);

    public static BranchScope All() => new() { AllBranches = true };
}
