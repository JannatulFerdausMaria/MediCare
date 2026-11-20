using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.PrescriptionItem in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class PrescriptionItem
{
    [Key]
    public long PrescriptionItemId { get; set; }
    public long PrescriptionId { get; set; }
    [Required]
    [StringLength(200)]
    public string MedicineName { get; set; } = string.Empty;
    [StringLength(100)]
    public string? Strength { get; set; }
    [Required]
    [StringLength(100)]
    public string Dose { get; set; } = string.Empty;
    [Required]
    [StringLength(100)]
    public string Frequency { get; set; } = string.Empty;
    public int DurationDays { get; set; }
    [Column(TypeName = "decimal(10, 2)")]
    public decimal Quantity { get; set; }
    [Column(TypeName = "decimal(10, 2)")]
    public decimal DispensedQuantity { get; set; }
    [StringLength(500)]
    public string? Instructions { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(PrescriptionId))]
    public virtual Prescription Prescription { get; set; } = null!;
}
