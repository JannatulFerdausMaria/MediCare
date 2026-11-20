using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Invoice in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Invoice
{
    [Key]
    public long InvoiceId { get; set; }
    [Required]
    [StringLength(40)]
    public string InvoiceNo { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public int BranchId { get; set; }
    public long? AppointmentId { get; set; }
    public long? ConsultationId { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal Subtotal { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal DiscountAmount { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal TaxAmount { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal TotalAmount { get; set; }
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime IssuedAt { get; set; }
    public DateTime? DueDate { get; set; }
    public DateTime? FinalizedAt { get; set; }
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(AppointmentId))]
    public virtual Appointment? Appointment { get; set; }

    [ForeignKey(nameof(BranchId))]
    public virtual Branch Branch { get; set; } = null!;

    [ForeignKey(nameof(ConsultationId))]
    public virtual Consultation? Consultation { get; set; }

    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;

    public virtual ICollection<InsuranceClaim> InsuranceClaims { get; set; } = new List<InsuranceClaim>();

    public virtual ICollection<InvoiceItem> InvoiceItems { get; set; } = new List<InvoiceItem>();

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
}
