using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// User Management (Task 19). Identity work (create account, password, role) stays in the controller
/// with UserManager; this facade handles the list, the doctor profile link and the staff branches.
/// </summary>
public interface IUserManagementFacade
{
    Task<UserListModel> SearchAsync(UserFilter? filter);

    Task<UserLookups> GetLookupsAsync(string? userId);
    Task<UserLinks> GetLinksAsync(string userId);

    Task<int> CountActiveInRoleAsync(string role);

    // Checks before an account is made, so a half-made account is never left behind.
    Task<SimpleResult> ValidateDoctorLinkAsync(string? userId, int? doctorId);
    Task<SimpleResult> ValidateBranchesAsync(string role, IReadOnlyCollection<int> branchIds);

    // doctorId null = remove the link. The doctor profile itself is never deleted.
    Task<SimpleResult> SetDoctorLinkAsync(string userId, int? doctorId);

    // Replaces the user's active branches (first one = primary). Empty list = no branch.
    Task<SimpleResult> SetBranchesAsync(string userId, IReadOnlyCollection<int> branchIds, string adminUserId);
}
