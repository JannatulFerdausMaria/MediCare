using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

public class HomeViewModel
{
    public List<PublicDepartment> Departments { get; set; } = new();
    public List<PublicDoctor> FeaturedDoctors { get; set; } = new();
    public DirectoryFilterOptions Options { get; set; } = new();
    public int DoctorCount { get; set; }
    public int BranchCount { get; set; }
}

public class DoctorListViewModel
{
    public DoctorSearchFilter Filter { get; set; } = new();
    public DoctorSearchResult Result { get; set; } = new();
    public DirectoryFilterOptions Options { get; set; } = new();

    // Set when the list is opened from a department.
    public PublicDepartment? Department { get; set; }

    public bool HasFilter =>
        !string.IsNullOrWhiteSpace(Filter.Search) || Filter.DepartmentId.HasValue ||
        Filter.SpecialtyId.HasValue || Filter.BranchId.HasValue || !string.IsNullOrWhiteSpace(Filter.Gender);
}

public class DoctorProfileViewModel
{
    public PublicDoctor Doctor { get; set; } = new();

    // The branch/department whose slots are shown.
    public DoctorLocation? Location { get; set; }
    public DateTime FromDate { get; set; } = DateTime.Today;
    public SlotGridViewModel Grid { get; set; } = new();
}
