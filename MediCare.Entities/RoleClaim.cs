using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.RoleClaim in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class RoleClaim
{
    [Key]
    public int Id { get; set; }
    [Required]
    [StringLength(450)]
    public string RoleId { get; set; } = string.Empty;
    public string? ClaimType { get; set; }
    public string? ClaimValue { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(RoleId))]
    public virtual Role Role { get; set; } = null!;
}
