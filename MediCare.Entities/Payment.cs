using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Payment in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Payment
{
    [Key]
    public long PaymentId { get; set; }
    public long InvoiceId { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal Amount { get; set; }
    [Required]
    [StringLength(3)]
    public string Currency { get; set; } = string.Empty;
    [Required]
    [StringLength(30)]
    public string PaymentMethod { get; set; } = string.Empty;
    [StringLength(100)]
    public string? GatewayName { get; set; }
    [StringLength(150)]
    public string? GatewayTxnId { get; set; }
    [StringLength(150)]
    public string? IdempotencyKey { get; set; }
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime? PaidAt { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(InvoiceId))]
    public virtual Invoice Invoice { get; set; } = null!;

    public virtual ICollection<Refund> Refunds { get; set; } = new List<Refund>();
}
