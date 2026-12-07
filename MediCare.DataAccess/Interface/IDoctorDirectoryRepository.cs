using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

/// <summary>
/// Read-only queries for the public website (doctor directory).
/// A doctor is "public" only when the doctor, the assignment, the branch-department,
/// the branch and the department are all active.
/// </summary>
public interface IDoctorDirectoryRepository
{
    /// <summary>Doctors that match the filters, one page at a time. Returns the page and the total count.</summary>
    Task<(List<Doctor> Doctors, int Total)> SearchDoctorsAsync(
        string? search, int? departmentId, int? specialtyId, int? branchId, string? gender,
        string? sort, int skip, int take);

    /// <summary>One public doctor with specialties, or null when not public.</summary>
    Task<Doctor?> GetPublicDoctorAsync(int doctorId);

    /// <summary>Public (bookable) assignments of the doctors, with Branch and Department.</summary>
    Task<List<DoctorBranchDepartment>> GetPublicAssignmentsAsync(IEnumerable<int> doctorIds);

    /// <summary>One public assignment, or null when it is not public.</summary>
    Task<DoctorBranchDepartment?> GetPublicAssignmentAsync(int doctorBranchDepartmentId);

    /// <summary>Active departments that have at least one public doctor, with the doctor count.</summary>
    Task<List<(Department Department, int DoctorCount)>> GetPublicDepartmentsAsync();

    Task<List<Branch>> GetActiveBranchesAsync();
    Task<List<Specialty>> GetActiveSpecialtiesAsync();
    Task<int> CountPublicDoctorsAsync();
}
