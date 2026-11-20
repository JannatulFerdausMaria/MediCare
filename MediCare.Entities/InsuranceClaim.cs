using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.InsuranceClaim in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class InsuranceClaim
{
    [Key]
    public long InsuranceClaimId { get; set; }
    [Required]
    [StringLength(40)]
    public string ClaimNo { get; set; } = string.Empty;
    public long InvoiceId { get; set; }
    public long InsurancePolicyId { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal ClaimedAmount { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal ApprovedAmount { get; set; }
    [Required]
    [StringLength(25)]
    public string Status { get; set; } = string.Empty;
    public DateTime? SubmittedAt { get; set; }
    public DateTime? SettledAt { get; set; }
    [StringLength(1000)]
    public string? Notes { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(InvoiceId))]
    public virtual Invoice Invoice { get; set; } = null!;

    [ForeignKey(nameof(InsurancePolicyId))]
    public virtual InsurancePolicy InsurancePolicy { get; set; } = null!;
}
