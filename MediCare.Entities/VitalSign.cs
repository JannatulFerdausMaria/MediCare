using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.VitalSign in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class VitalSign
{
    [Key]
    public long VitalSignId { get; set; }
    public long ConsultationId { get; set; }
    [StringLength(20)]
    public string? BloodPressure { get; set; }
    [Column(TypeName = "decimal(6, 2)")]
    public decimal? Pulse { get; set; }
    [Column(TypeName = "decimal(5, 2)")]
    public decimal? Temperature { get; set; }
    [Column(TypeName = "decimal(5, 2)")]
    public decimal? SpO2 { get; set; }
    [Column(TypeName = "decimal(6, 2)")]
    public decimal? Weight { get; set; }
    [Column(TypeName = "decimal(6, 2)")]
    public decimal? Height { get; set; }
    [Required]
    [StringLength(450)]
    public string RecordedByUserId { get; set; } = string.Empty;
    public DateTime RecordedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(ConsultationId))]
    public virtual Consultation Consultation { get; set; } = null!;

    [ForeignKey(nameof(RecordedByUserId))]
    public virtual ApplicationUser RecordedByUser { get; set; } = null!;
}
