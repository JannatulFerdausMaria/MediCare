namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.AppointmentWaitlist in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class AppointmentWaitlist
{
    public long AppointmentWaitlistId { get; set; }
    public int PatientId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public DateTime PreferredDateFrom { get; set; }
    public DateTime PreferredDateTo { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime? NotifiedAt { get; set; }
    public DateTime? ResponseDeadline { get; set; }
    public DateTime CreatedAt { get; set; }
}
