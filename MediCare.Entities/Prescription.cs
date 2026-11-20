using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Prescription in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Prescription
{
    [Key]
    public long PrescriptionId { get; set; }
    public long ConsultationId { get; set; }
    public int DoctorId { get; set; }
    public int PatientId { get; set; }
    [Required]
    [StringLength(40)]
    public string PrescriptionNo { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Notes { get; set; }
    public DateTime IssuedAt { get; set; }
    public DateTime? ValidUntil { get; set; }
    public DateTime? FinalizedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(ConsultationId))]
    public virtual Consultation Consultation { get; set; } = null!;

    [ForeignKey(nameof(DoctorId))]
    public virtual Doctor Doctor { get; set; } = null!;

    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;

    public virtual ICollection<PrescriptionItem> PrescriptionItems { get; set; } = new List<PrescriptionItem>();
}
