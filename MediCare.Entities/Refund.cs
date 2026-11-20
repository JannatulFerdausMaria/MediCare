using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Refund in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Refund
{
    [Key]
    public long RefundId { get; set; }
    public long PaymentId { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal RefundAmount { get; set; }
    [Required]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    [Required]
    [StringLength(450)]
    public string RequestedByUserId { get; set; } = string.Empty;
    [StringLength(450)]
    public string? ApprovedByUserId { get; set; }
    public DateTime RequestedAt { get; set; }
    public DateTime? ApprovedAt { get; set; }
    [StringLength(150)]
    public string? GatewayRefundId { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(ApprovedByUserId))]
    public virtual ApplicationUser? ApprovedByUser { get; set; }

    [ForeignKey(nameof(PaymentId))]
    public virtual Payment Payment { get; set; } = null!;

    [ForeignKey(nameof(RequestedByUserId))]
    public virtual ApplicationUser RequestedByUser { get; set; } = null!;
}
