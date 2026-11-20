using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.AppointmentStatusHistory in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class AppointmentStatusHistory
{
    [Key]
    public long AppointmentStatusHistoryId { get; set; }
    public long AppointmentId { get; set; }
    [StringLength(20)]
    public string? OldStatus { get; set; }
    [Required]
    [StringLength(20)]
    public string NewStatus { get; set; } = string.Empty;
    [StringLength(450)]
    public string? ChangedByUserId { get; set; }
    public DateTime ChangedAt { get; set; }
    [StringLength(500)]
    public string? Reason { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(AppointmentId))]
    public virtual Appointment Appointment { get; set; } = null!;

    [ForeignKey(nameof(ChangedByUserId))]
    public virtual ApplicationUser? ChangedByUser { get; set; }
}
