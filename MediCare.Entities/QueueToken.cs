namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.QueueToken in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class QueueToken
{
    public long QueueTokenId { get; set; }
    public long? AppointmentId { get; set; }
    public int PatientId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public DateTime TokenDate { get; set; }
    public int TokenNumber { get; set; }
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime? CalledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }
}
