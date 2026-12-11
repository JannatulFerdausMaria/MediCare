using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

/// <summary>
/// User Management (Task 19): the user list, doctor profile link and staff branches.
/// Creating users, passwords and roles go through ASP.NET Identity (UserManager), not this repository.
/// </summary>
public interface IUserManagementRepository
{
    // role: null = all. active: null = all.
    Task<List<UserRow>> SearchAsync(string? search, string? role, bool? active, int take);

    // Number of users in each role (only users who have a role).
    Task<Dictionary<string, int>> CountByRoleAsync();

    // Number of ACTIVE users in a role (used to keep at least one active Super Admin).
    Task<int> CountActiveInRoleAsync(string role);

    // Doctor profiles that can be linked to this user: not linked yet, or already linked to this user.
    Task<List<Doctor>> GetLinkableDoctorsAsync(string? userId);

    Task<Doctor?> FindDoctorByUserIdAsync(string userId);
    Task<Doctor?> FindDoctorAsync(int doctorId);

    Task<bool> HasPatientProfileAsync(string userId);

    Task<List<Branch>> GetActiveBranchesAsync();
    Task<List<int>> GetActiveBranchIdsAsync(string userId);

    // All rows of the user (active and inactive), tracked, for changing.
    Task<List<UserBranch>> GetUserBranchesAsync(string userId);
    Task<List<int>> FindExistingBranchIdsAsync(IReadOnlyCollection<int> branchIds);

    void Add(UserBranch userBranch);
    Task SaveAsync();
}
