using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserClaim in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserClaim
{
    [Key]
    public int Id { get; set; }
    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;
    public string? ClaimType { get; set; }
    public string? ClaimValue { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;
}
