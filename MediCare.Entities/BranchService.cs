using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.BranchService in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class BranchService
{
    [Key]
    public int BranchServiceId { get; set; }
    public int BranchId { get; set; }
    [Required]
    [StringLength(30)]
    public string ServiceCode { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    public string ServiceName { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal BasePrice { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(BranchId))]
    public virtual Branch Branch { get; set; } = null!;
}
