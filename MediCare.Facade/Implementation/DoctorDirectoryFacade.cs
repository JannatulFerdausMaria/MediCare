using MediCare.DataAccess.Interface;
using MediCare.Entities;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;

namespace MediCare.Facade.Implementation;

public class DoctorDirectoryFacade : IDoctorDirectoryFacade
{
    private readonly IDoctorDirectoryRepository _repository;

    public DoctorDirectoryFacade(IDoctorDirectoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<DoctorSearchResult> SearchAsync(DoctorSearchFilter filter, int pageSize)
    {
        var page = Math.Max(1, filter.Page);

        var (doctors, total) = await _repository.SearchDoctorsAsync(
            filter.Search, filter.DepartmentId, filter.SpecialtyId, filter.BranchId, filter.Gender,
            filter.Sort, (page - 1) * pageSize, pageSize);

        var assignments = await _repository.GetPublicAssignmentsAsync(doctors.Select(d => d.DoctorId));

        return new DoctorSearchResult
        {
            Doctors = doctors.Select(d => ToPublic(d, assignments)).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<PublicDoctor?> GetDoctorAsync(int doctorId)
    {
        var doctor = await _repository.GetPublicDoctorAsync(doctorId);
        if (doctor is null) return null;

        var assignments = await _repository.GetPublicAssignmentsAsync(new[] { doctorId });
        return ToPublic(doctor, assignments);
    }

    public async Task<(PublicDoctor Doctor, DoctorLocation Location)?> GetLocationAsync(int assignmentId)
    {
        var assignment = await _repository.GetPublicAssignmentAsync(assignmentId);
        if (assignment is null) return null;

        var doctor = await GetDoctorAsync(assignment.DoctorId);
        var location = doctor?.Locations.FirstOrDefault(l => l.AssignmentId == assignmentId);

        if (doctor is null || location is null) return null;
        return (doctor, location);
    }

    public async Task<List<PublicDepartment>> GetDepartmentsAsync()
    {
        return (await _repository.GetPublicDepartmentsAsync())
            .Select(x => new PublicDepartment
            {
                DepartmentId = x.Department.DepartmentId,
                DepartmentName = x.Department.DepartmentName,
                Description = x.Department.Description,
                DoctorCount = x.DoctorCount
            })
            .ToList();
    }

    public async Task<PublicDepartment?> GetDepartmentAsync(int departmentId)
    {
        return (await GetDepartmentsAsync()).FirstOrDefault(d => d.DepartmentId == departmentId);
    }

    public async Task<DirectoryFilterOptions> GetFilterOptionsAsync()
    {
        var departments = await GetDepartmentsAsync();
        var specialties = await _repository.GetActiveSpecialtiesAsync();
        var branches = await _repository.GetActiveBranchesAsync();

        return new DirectoryFilterOptions
        {
            Departments = departments.Select(d => new OptionItem { Id = d.DepartmentId, Name = d.DepartmentName }).ToList(),
            Specialties = specialties.Select(s => new OptionItem { Id = s.SpecialtyId, Name = s.SpecialtyName }).ToList(),
            Branches = branches.Select(b => new OptionItem { Id = b.BranchId, Name = $"{b.BranchName} ({b.City})" }).ToList()
        };
    }

    public Task<int> CountDoctorsAsync() => _repository.CountPublicDoctorsAsync();

    // ---------------- mapping ----------------

    private static PublicDoctor ToPublic(Doctor doctor, List<DoctorBranchDepartment> assignments)
    {
        var specialties = doctor.DoctorSpecialties
            .Where(s => s.Specialty is not null && s.Specialty.IsActive)
            .OrderByDescending(s => s.IsPrimary)
            .ThenBy(s => s.Specialty.SpecialtyName)
            .ToList();

        return new PublicDoctor
        {
            DoctorId = doctor.DoctorId,
            FullName = doctor.FullName,
            Gender = doctor.Gender,
            Qualification = doctor.Qualification,
            YearsOfExperience = doctor.YearsOfExperience,
            ConsultationFee = doctor.ConsultationFee,
            Bio = doctor.Bio,
            ProfileImage = doctor.ProfileImage,
            PrimarySpecialty = specialties.FirstOrDefault()?.Specialty.SpecialtyName,
            Specialties = specialties.Select(s => s.Specialty.SpecialtyName).ToList(),
            Locations = assignments
                .Where(a => a.DoctorId == doctor.DoctorId)
                .OrderByDescending(a => a.IsPrimary)
                .ThenBy(a => a.BranchDepartment?.Branch?.BranchName)
                .Select(a => new DoctorLocation
                {
                    AssignmentId = a.DoctorBranchDepartmentId,
                    BranchId = a.BranchDepartment?.BranchId ?? 0,
                    BranchName = a.BranchDepartment?.Branch?.BranchName ?? "",
                    BranchAddress = a.BranchDepartment?.Branch is { } b ? $"{b.AddressLine}, {b.City}" : "",
                    BranchPhone = a.BranchDepartment?.Branch?.Phone ?? "",
                    DepartmentId = a.BranchDepartment?.DepartmentId ?? 0,
                    DepartmentName = a.BranchDepartment?.Department?.DepartmentName ?? "",
                    IsPrimary = a.IsPrimary
                })
                .ToList()
        };
    }
}
