using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Permission in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Permission
{
    [Key]
    public int PermissionId { get; set; }
    [Required]
    [StringLength(100)]
    public string PermissionName { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string ModuleName { get; set; } = string.Empty;
    [StringLength(300)]
    public string? Description { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
