using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.InvoiceItem in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class InvoiceItem
{
    [Key]
    public long InvoiceItemId { get; set; }
    public long InvoiceId { get; set; }
    [Required]
    [StringLength(50)]
    public string ItemType { get; set; } = string.Empty;
    [Required]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;
    [Column(TypeName = "decimal(10, 2)")]
    public decimal Quantity { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal UnitPrice { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal DiscountAmount { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal TaxAmount { get; set; }
    [Column(TypeName = "decimal(18, 2)")]
    public decimal LineTotal { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(InvoiceId))]
    public virtual Invoice Invoice { get; set; } = null!;
}
