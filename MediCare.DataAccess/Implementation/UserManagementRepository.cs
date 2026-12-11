using MediCare.DataAccess.Interface;
using MediCare.DataAccess.Models;
using MediCare.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.DataAccess.Implementation;

public class UserManagementRepository : IUserManagementRepository
{
    private readonly ApplicationDbContext _context;

    public UserManagementRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<UserRow>> SearchAsync(string? search, string? role, bool? active, int take)
    {
        var query = _context.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(u => u.FullName.Contains(s)
                                  || (u.Email != null && u.Email.Contains(s))
                                  || (u.PhoneNumber != null && u.PhoneNumber.Contains(s)));
        }

        if (!string.IsNullOrWhiteSpace(role))
            query = query.Where(u => u.UserRoles.Any(ur => ur.Role.Name == role));

        if (active.HasValue)
            query = query.Where(u => u.IsActive == active.Value);

        var rows = await query
            .OrderByDescending(u => u.CreatedAt)
            .Take(take)
            .Select(u => new UserRow
            {
                UserId = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                PhoneNumber = u.PhoneNumber,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                LockoutEnd = u.LockoutEnd,
                Roles = u.UserRoles.Select(ur => ur.Role.Name!).ToList(),
                DoctorName = u.Doctors.Select(d => d.FullName).FirstOrDefault(),
                Branches = u.UserUserBranches
                    .Where(ub => ub.IsActive)
                    .Select(ub => ub.Branch.BranchName)
                    .ToList()
            })
            .ToListAsync();

        return rows;
    }

    public async Task<Dictionary<string, int>> CountByRoleAsync()
    {
        return await _context.UserRoles.AsNoTracking()
            .GroupBy(ur => ur.Role.Name!)
            .Select(g => new { Role = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Role, x => x.Count);
    }

    public Task<int> CountActiveInRoleAsync(string role)
    {
        return _context.UserRoles.AsNoTracking()
            .CountAsync(ur => ur.Role.Name == role && ur.User.IsActive);
    }

    public Task<List<Doctor>> GetLinkableDoctorsAsync(string? userId)
    {
        return _context.Doctors.AsNoTracking()
            .Where(d => d.IsActive && (d.UserId == null || d.UserId == userId))
            .OrderBy(d => d.FullName)
            .ToListAsync();
    }

    public Task<Doctor?> FindDoctorByUserIdAsync(string userId)
    {
        return _context.Doctors.FirstOrDefaultAsync(d => d.UserId == userId);
    }

    public Task<Doctor?> FindDoctorAsync(int doctorId)
    {
        return _context.Doctors.FirstOrDefaultAsync(d => d.DoctorId == doctorId);
    }

    public Task<bool> HasPatientProfileAsync(string userId)
    {
        return _context.Patients.AnyAsync(p => p.UserId == userId);
    }

    public Task<List<Branch>> GetActiveBranchesAsync()
    {
        return _context.Branches.AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.BranchName)
            .ToListAsync();
    }

    public Task<List<int>> GetActiveBranchIdsAsync(string userId)
    {
        return _context.UserBranches.AsNoTracking()
            .Where(ub => ub.UserId == userId && ub.IsActive)
            .Select(ub => ub.BranchId)
            .Distinct()
            .ToListAsync();
    }

    public Task<List<UserBranch>> GetUserBranchesAsync(string userId)
    {
        return _context.UserBranches
            .Where(ub => ub.UserId == userId)
            .ToListAsync();
    }

    public Task<List<int>> FindExistingBranchIdsAsync(IReadOnlyCollection<int> branchIds)
    {
        var ids = branchIds.ToList();

        return _context.Branches.AsNoTracking()
            .Where(b => ids.Contains(b.BranchId) && b.IsActive)
            .Select(b => b.BranchId)
            .ToListAsync();
    }

    public void Add(UserBranch userBranch) => _context.UserBranches.Add(userBranch);


    public Task SaveAsync() => _context.SaveChangesAsync();
}
