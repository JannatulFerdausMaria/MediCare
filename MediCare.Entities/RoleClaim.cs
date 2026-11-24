
using Microsoft.AspNetCore.Identity;

namespace MediCare.Entities;

/// <summary>
/// Custom Identity role claim entity for MediCare.
/// Maps to the existing dbo.RoleClaim table.
/// </summary>
public class RoleClaim : IdentityRoleClaim<string>
{
    // Navigation property
    public virtual Role Role { get; set; } = null!;
}
