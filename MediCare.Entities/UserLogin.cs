using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserLogin in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserLogin
{
    [Required]
    [StringLength(128)]
    public string LoginProvider { get; set; } = string.Empty;
    [Required]
    [StringLength(128)]
    public string ProviderKey { get; set; } = string.Empty;
    public string? ProviderDisplayName { get; set; }
    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;
}
