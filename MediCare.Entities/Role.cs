using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Role in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Role
{
    [Key]
    [Required]
    [StringLength(450)]
    public string Id { get; set; } = string.Empty;
    [StringLength(256)]
    public string? Name { get; set; }
    [Required]
    [StringLength(256)]
    public string NormalizedName { get; set; } = string.Empty;
    [Required]
    public string ConcurrencyStamp { get; set; } = string.Empty;

    // Navigation properties (relationships follow MediCareDB foreign keys)
    public virtual ICollection<RoleClaim> RoleClaims { get; set; } = new List<RoleClaim>();

    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}
