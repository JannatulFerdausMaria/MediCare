using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Appointment in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Appointment
{
    [Key]
    public long AppointmentId { get; set; }
    [Required]
    [StringLength(40)]
    public string AppointmentNo { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public long ScheduleSlotId { get; set; }
    [Required]
    [StringLength(20)]
    public string AppointmentType { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    [Column(TypeName = "decimal(18, 2)")]
    public decimal ConsultationFee { get; set; }
    public bool PaymentRequired { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsSlotReserved { get; set; }
    [Required]
    [StringLength(20)]
    public string BookingSource { get; set; } = string.Empty;
    [StringLength(450)]
    public string? BookedByUserId { get; set; }
    [StringLength(500)]
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(BookedByUserId))]
    public virtual ApplicationUser? BookedByUser { get; set; }

    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey(nameof(ScheduleSlotId))]
    public virtual ScheduleSlot ScheduleSlot { get; set; } = null!;

    public virtual ICollection<AppointmentStatusHistory> AppointmentStatusHistories { get; set; } = new List<AppointmentStatusHistory>();

    public virtual ICollection<Consultation> Consultations { get; set; } = new List<Consultation>();

    public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual ICollection<QueueToken> QueueTokens { get; set; } = new List<QueueToken>();
}
