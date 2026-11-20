using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.InsurancePolicy in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class InsurancePolicy
{
    [Key]
    public long InsurancePolicyId { get; set; }
    public int PatientId { get; set; }
    [Required]
    [StringLength(150)]
    public string ProviderName { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string PolicyNumber { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? CoverageDetails { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal? CoverageLimit { get; set; }
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;

    public virtual ICollection<InsuranceClaim> InsuranceClaims { get; set; } = new List<InsuranceClaim>();
}
