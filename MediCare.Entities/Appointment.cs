namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Appointment in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Appointment
{
    public long AppointmentId { get; set; }
    public string AppointmentNo { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public long ScheduleSlotId { get; set; }
    public string AppointmentType { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public decimal ConsultationFee { get; set; }
    public bool PaymentRequired { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public bool IsSlotReserved { get; set; }
    public string BookingSource { get; set; } = string.Empty;
    public string? BookedByUserId { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();
}
