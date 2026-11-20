using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.RolePermission in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class RolePermission
{
    [Required]
    [StringLength(450)]
    public string RoleId { get; set; } = string.Empty;
    public int PermissionId { get; set; }
    [Key]
    public int RolePermissionId { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(PermissionId))]
    public virtual Permission Permission { get; set; } = null!;

    [ForeignKey(nameof(RoleId))]
    public virtual Role Role { get; set; } = null!;
}
