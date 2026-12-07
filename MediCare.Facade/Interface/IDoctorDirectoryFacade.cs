using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// Public website: department -> doctor -> profile -> available slots.
/// Only active doctors in an active branch/department are returned.
/// </summary>
public interface IDoctorDirectoryFacade
{
    Task<DoctorSearchResult> SearchAsync(DoctorSearchFilter filter, int pageSize);
    Task<PublicDoctor?> GetDoctorAsync(int doctorId);

    /// <summary>The assignment, only if it is public. Used before showing or booking slots.</summary>
    Task<(PublicDoctor Doctor, DoctorLocation Location)?> GetLocationAsync(int assignmentId);

    Task<List<PublicDepartment>> GetDepartmentsAsync();
    Task<PublicDepartment?> GetDepartmentAsync(int departmentId);
    Task<DirectoryFilterOptions> GetFilterOptionsAsync();
    Task<int> CountDoctorsAsync();
}
