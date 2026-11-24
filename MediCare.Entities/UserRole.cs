
using Microsoft.AspNetCore.Identity;

namespace MediCare.Entities;

/// <summary>
/// Custom Identity user-role entity for MediCare.
/// Maps user and role relationships to the existing dbo.UserRole table.
/// </summary>
public class UserRole : IdentityUserRole<string>
{
    // Navigation properties
    public virtual ApplicationUser User { get; set; } = null!;

    public virtual Role Role { get; set; } = null!;
}
