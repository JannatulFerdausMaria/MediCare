using Microsoft.AspNetCore.Identity;

namespace MediCare.Entities;

/// <summary>
/// Custom Identity role entity for the MediCare healthcare management system.
/// Mapped to the existing dbo.Role table.
/// </summary>
public class Role : IdentityRole<string>
{
    // MediCare-specific navigation properties
    public virtual ICollection<RoleClaim> RoleClaims { get; set; } = new List<RoleClaim>();

    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}