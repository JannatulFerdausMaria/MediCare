using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// User Management (Task 19): list, doctor profile link, staff branches.
/// Changes of Doctor.UserId and UserBranch rows are written to the AuditLog automatically
/// (AuditSaveChangesInterceptor) or by the controller.
/// </summary>
public class UserManagementFacade : IUserManagementFacade
{
    public const int MaxRows = 500;

    private readonly IUserManagementRepository _repository;

    public UserManagementFacade(IUserManagementRepository repository)
    {
        _repository = repository;
    }

    public async Task<UserListModel> SearchAsync(UserFilter? filter)
    {
        filter ??= new UserFilter();

        filter.Q = string.IsNullOrWhiteSpace(filter.Q) ? null : filter.Q.Trim();
        filter.Role = AppRoles.AssignableRoles.Contains(filter.Role) ? filter.Role : null;

        bool? active = filter.Status switch
        {
            "active" => true,
            "inactive" => false,
            _ => null
        };

        return new UserListModel
        {
            Filter = filter,
            Users = await _repository.SearchAsync(filter.Q, filter.Role, active, MaxRows),
            RoleCounts = await _repository.CountByRoleAsync(),
            MaxRows = MaxRows
        };
    }

    public async Task<UserLookups> GetLookupsAsync(string? userId)
    {
        return new UserLookups
        {
            Doctors = await _repository.GetLinkableDoctorsAsync(userId),
            Branches = await _repository.GetActiveBranchesAsync()
        };
    }

    public async Task<UserLinks> GetLinksAsync(string userId)
    {
        var doctor = await _repository.FindDoctorByUserIdAsync(userId);

        return new UserLinks
        {
            DoctorId = doctor?.DoctorId,
            DoctorName = doctor?.FullName,
            BranchIds = await _repository.GetActiveBranchIdsAsync(userId),
            HasPatientProfile = await _repository.HasPatientProfileAsync(userId)
        };
    }

    public Task<int> CountActiveInRoleAsync(string role) => _repository.CountActiveInRoleAsync(role);

    public async Task<SimpleResult> ValidateDoctorLinkAsync(string? userId, int? doctorId)
    {
        if (!doctorId.HasValue)
            return SimpleResult.Fail("Select the doctor profile for this Doctor account.");

        var doctor = await _repository.FindDoctorAsync(doctorId.Value);

        if (doctor is null || !doctor.IsActive)
            return SimpleResult.Fail("Doctor profile not found or inactive.");

        if (doctor.UserId is not null && doctor.UserId != userId)
            return SimpleResult.Fail($"{doctor.FullName} is already linked to another login account.");

        return SimpleResult.Ok();
    }

    public async Task<SimpleResult> ValidateBranchesAsync(string role, IReadOnlyCollection<int> branchIds)
    {
        if (AppRoles.NeedsBranch(role) && branchIds.Count == 0)
            return SimpleResult.Fail($"A {AppRoles.DisplayName(role)} must have at least one branch.");

        if (branchIds.Count > 0 && !AppRoles.CanHaveBranch(role))
            return SimpleResult.Fail($"A {AppRoles.DisplayName(role)} account does not use branches.");

        var existing = await _repository.FindExistingBranchIdsAsync(branchIds);

        if (existing.Count != branchIds.Distinct().Count())
            return SimpleResult.Fail("One of the selected branches was not found or is inactive.");

        return SimpleResult.Ok();
    }

    public async Task<SimpleResult> SetDoctorLinkAsync(string userId, int? doctorId)
    {
        if (doctorId.HasValue)
        {
            var check = await ValidateDoctorLinkAsync(userId, doctorId);
            if (!check.Success) return check;
        }

        // One login = one doctor profile: remove the old link first.
        var current = await _repository.FindDoctorByUserIdAsync(userId);

        if (current is not null && current.DoctorId != doctorId)
        {
            current.UserId = null;
            current.UpdatedAt = DateTime.UtcNow;
        }

        if (doctorId.HasValue && current?.DoctorId != doctorId)
        {
            var doctor = await _repository.FindDoctorAsync(doctorId.Value);
            doctor!.UserId = userId;
            doctor.UpdatedAt = DateTime.UtcNow;
        }

        await _repository.SaveAsync();
        return SimpleResult.Ok();
    }

    public async Task<SimpleResult> SetBranchesAsync(string userId, IReadOnlyCollection<int> branchIds, string adminUserId)
    {
        var wanted = branchIds.Distinct().ToList();
        var rows = await _repository.GetUserBranchesAsync(userId);
        var now = DateTime.UtcNow;

        // Turn off branches that are no longer selected (rows are kept for history).
        foreach (var row in rows.Where(r => r.IsActive && !wanted.Contains(r.BranchId)))
        {
            row.IsActive = false;
            row.IsPrimary = false;
        }

        for (var i = 0; i < wanted.Count; i++)
        {
            var branchId = wanted[i];
            var isPrimary = i == 0;
            var row = rows.FirstOrDefault(r => r.BranchId == branchId);

            if (row is null)
            {
                _repository.Add(new UserBranch
                {
                    UserId = userId,
                    BranchId = branchId,
                    IsPrimary = isPrimary,
                    IsActive = true,
                    AssignedAt = now,
                    AssignedByUserId = adminUserId
                });
            }
            else
            {
                if (!row.IsActive)
                {
                    row.IsActive = true;
                    row.AssignedAt = now;
                    row.AssignedByUserId = adminUserId;
                }

                row.IsPrimary = isPrimary;
            }
        }

        await _repository.SaveAsync();
        return SimpleResult.Ok();
    }
}
