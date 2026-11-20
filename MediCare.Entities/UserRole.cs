using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserRole in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserRole
{
    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;
    [Required]
    [StringLength(450)]
    public string RoleId { get; set; } = string.Empty;

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;

    [ForeignKey(nameof(RoleId))]
    public virtual Role Role { get; set; } = null!;
}
