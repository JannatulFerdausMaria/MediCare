using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.UserBranch in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class UserBranch
{
    [Required]
    [StringLength(450)]
    public string UserId { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public bool IsPrimary { get; set; }
    public bool IsActive { get; set; }
    public DateTime AssignedAt { get; set; }
    [StringLength(450)]
    public string? AssignedByUserId { get; set; }
    [Key]
    public int UserBranchId { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(AssignedByUserId))]
    public virtual ApplicationUser? AssignedByUser { get; set; }

    [ForeignKey(nameof(BranchId))]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser User { get; set; } = null!;
}
