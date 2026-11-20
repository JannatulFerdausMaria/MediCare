using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserToken in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserToken
{
    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;
    [Required]
    [StringLength(128)]
    public string LoginProvider { get; set; } = string.Empty;
    [Required]
    [StringLength(128)]
    public string Name { get; set; } = string.Empty;
    public string? Value { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;
}
