using MediCare.DataAccess.Interface;
using MediCare.Entities;
using Microsoft.EntityFrameworkCore;

namespace MediCare.DataAccess.Implementation;

public class DoctorDirectoryRepository : IDoctorDirectoryRepository
{
    private readonly ApplicationDbContext _context;

    public DoctorDirectoryRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    // The one rule for "visible on the website". Every query below starts from here.
    private IQueryable<DoctorBranchDepartment> PublicAssignments()
    {
        var today = DateTime.Today;

        return _context.DoctorBranchDepartments
            .AsNoTracking()
            .Where(a => a.IsActive
                        && (a.EndDate == null || a.EndDate >= today)
                        && a.Doctor!.IsActive
                        && a.BranchDepartment!.IsActive
                        && a.BranchDepartment.Branch!.IsActive
                        && a.BranchDepartment.Department!.IsActive);
    }

    public async Task<(List<Doctor> Doctors, int Total)> SearchDoctorsAsync(
        string? search, int? departmentId, int? specialtyId, int? branchId, string? gender,
        string? sort, int skip, int take)
    {
        var assignments = PublicAssignments();

        if (departmentId.HasValue)
            assignments = assignments.Where(a => a.BranchDepartment!.DepartmentId == departmentId.Value);

        if (branchId.HasValue)
            assignments = assignments.Where(a => a.BranchDepartment!.BranchId == branchId.Value);

        var doctorIds = assignments.Select(a => a.DoctorId).Distinct();

        var query = _context.Doctors
            .AsNoTracking()
            .Where(d => doctorIds.Contains(d.DoctorId));

        if (specialtyId.HasValue)
        {
            query = query.Where(d => d.DoctorSpecialties
                .Any(s => s.SpecialtyId == specialtyId.Value && s.Specialty.IsActive));
        }

        if (!string.IsNullOrWhiteSpace(gender))
            query = query.Where(d => d.Gender == gender);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();

            // Doctor name, qualification, specialty name or department name.
            query = query.Where(d =>
                d.FullName.Contains(term) ||
                d.Qualification.Contains(term) ||
                d.DoctorSpecialties.Any(s => s.Specialty.IsActive && s.Specialty.SpecialtyName.Contains(term)) ||
                d.DoctorBranchDepartments.Any(a => a.IsActive &&
                    a.BranchDepartment!.Department!.DepartmentName.Contains(term)));
        }

        var total = await query.CountAsync();

        query = sort switch
        {
            "fee" => query.OrderBy(d => d.ConsultationFee).ThenBy(d => d.FullName),
            "experience" => query.OrderByDescending(d => d.YearsOfExperience).ThenBy(d => d.FullName),
            _ => query.OrderBy(d => d.FullName)
        };

        var doctors = await query
            .Skip(skip)
            .Take(take)
            .Include(d => d.DoctorSpecialties)
                .ThenInclude(s => s.Specialty)
            .AsSplitQuery()
            .ToListAsync();

        return (doctors, total);
    }

    public async Task<Doctor?> GetPublicDoctorAsync(int doctorId)
    {
        var isPublic = await PublicAssignments().AnyAsync(a => a.DoctorId == doctorId);

        if (!isPublic) return null;

        return await _context.Doctors
            .AsNoTracking()
            .Include(d => d.DoctorSpecialties)
                .ThenInclude(s => s.Specialty)
            .FirstOrDefaultAsync(d => d.DoctorId == doctorId);
    }

    public async Task<List<DoctorBranchDepartment>> GetPublicAssignmentsAsync(IEnumerable<int> doctorIds)
    {
        var ids = doctorIds.Distinct().ToList();

        if (ids.Count == 0) return new List<DoctorBranchDepartment>();

        return await PublicAssignments()
            .Where(a => ids.Contains(a.DoctorId))
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Branch)
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Department)
            .OrderByDescending(a => a.IsPrimary)
            .ToListAsync();
    }

    public async Task<DoctorBranchDepartment?> GetPublicAssignmentAsync(int doctorBranchDepartmentId)
    {
        return await PublicAssignments()
            .Include(a => a.Doctor)
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Branch)
            .Include(a => a.BranchDepartment!).ThenInclude(bd => bd.Department)
            .FirstOrDefaultAsync(a => a.DoctorBranchDepartmentId == doctorBranchDepartmentId);
    }

    public async Task<List<(Department Department, int DoctorCount)>> GetPublicDepartmentsAsync()
    {
        var counts = await PublicAssignments()
            .Select(a => new { a.BranchDepartment!.DepartmentId, a.DoctorId })
            .Distinct()
            .GroupBy(x => x.DepartmentId)
            .Select(g => new { DepartmentId = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.DepartmentId, x => x.Count);

        var departments = await _context.Departments
            .AsNoTracking()
            .Where(d => d.IsActive && counts.Keys.Contains(d.DepartmentId))
            .OrderBy(d => d.DepartmentName)
            .ToListAsync();

        return departments.Select(d => (d, counts[d.DepartmentId])).ToList();
    }

    public Task<List<Branch>> GetActiveBranchesAsync()
    {
        return _context.Branches
            .AsNoTracking()
            .Where(b => b.IsActive)
            .OrderBy(b => b.BranchName)
            .ToListAsync();
    }

    public Task<List<Specialty>> GetActiveSpecialtiesAsync()
    {
        return _context.Specialties
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.SpecialtyName)
            .ToListAsync();
    }

    public Task<int> CountPublicDoctorsAsync()
    {
        return PublicAssignments().Select(a => a.DoctorId).Distinct().CountAsync();
    }
}
