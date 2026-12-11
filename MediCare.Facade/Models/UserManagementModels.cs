using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.Facade.Models;

/// <summary>
/// User Management list filter (Task 19).
/// </summary>
public class UserFilter
{
    public string? Q { get; set; }
    public string? Role { get; set; }

    // "active", "inactive" or empty (all).
    public string? Status { get; set; }
}

public class UserListModel
{
    public UserFilter Filter { get; set; } = new();
    public List<UserRow> Users { get; set; } = new();
    public Dictionary<string, int> RoleCounts { get; set; } = new();
    public int MaxRows { get; set; }
}

/// <summary>
/// Lists for the create / edit screens: doctor profiles that can be linked, and branches.
/// </summary>
public class UserLookups
{
    public List<Doctor> Doctors { get; set; } = new();
    public List<Branch> Branches { get; set; } = new();
}

/// <summary>
/// What a user is linked to now (edit screen).
/// </summary>
public class UserLinks
{
    public int? DoctorId { get; set; }
    public string? DoctorName { get; set; }
    public List<int> BranchIds { get; set; } = new();
    public bool HasPatientProfile { get; set; }
}
