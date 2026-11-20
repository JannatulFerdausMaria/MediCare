using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Feedback in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Feedback
{
    [Key]
    public long FeedbackId { get; set; }
    public int PatientId { get; set; }
    public long? AppointmentId { get; set; }
    public byte Rating { get; set; }
    [StringLength(100)]
    public string? Category { get; set; }
    [StringLength(1000)]
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(AppointmentId))]
    public virtual Appointment? Appointment { get; set; }

    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;
}
