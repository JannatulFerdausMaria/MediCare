namespace MediCare.Facade.Models;

/// <summary>
/// One place where a doctor sits (branch + department). Patients book against this.
/// </summary>
public class DoctorLocation
{
    public int AssignmentId { get; set; }          // DoctorBranchDepartmentId
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string BranchAddress { get; set; } = string.Empty;
    public string BranchPhone { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public bool IsPrimary { get; set; }

    public string Display => $"{BranchName} - {DepartmentName}";
}

/// <summary>
/// A doctor as shown on the public website (card and profile).
/// </summary>
public class PublicDoctor
{
    public int DoctorId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public string Qualification { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
    public decimal ConsultationFee { get; set; }
    public string? Bio { get; set; }
    public string? ProfileImage { get; set; }

    public string? PrimarySpecialty { get; set; }
    public List<string> Specialties { get; set; } = new();
    public List<DoctorLocation> Locations { get; set; } = new();

    // "Dr. Rahim Uddin" -> "RU" (used when there is no photo).
    public string Initials
    {
        get
        {
            var words = FullName.Replace("Dr.", "").Replace("Dr ", "")
                .Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return string.Concat(words.Take(2).Select(w => char.ToUpperInvariant(w[0])));
        }
    }
}

public class PublicDepartment
{
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int DoctorCount { get; set; }
}

public class OptionItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

/// <summary>Search filters on the "Find a Doctor" page.</summary>
public class DoctorSearchFilter
{
    public string? Search { get; set; }
    public int? DepartmentId { get; set; }
    public int? SpecialtyId { get; set; }
    public int? BranchId { get; set; }
    public string? Gender { get; set; }
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
}

public class DoctorSearchResult
{
    public List<PublicDoctor> Doctors { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(Total / (double)PageSize);
}

/// <summary>Dropdown lists for the search form.</summary>
public class DirectoryFilterOptions
{
    public List<OptionItem> Departments { get; set; } = new();
    public List<OptionItem> Specialties { get; set; } = new();
    public List<OptionItem> Branches { get; set; } = new();
}
