namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.ScheduleException in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class ScheduleException
{
    public int ScheduleExceptionId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public string ExceptionType { get; set; } = string.Empty;
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public TimeSpan? StartTime { get; set; }
    public TimeSpan? EndTime { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? ApprovedByUserId { get; set; }
    public DateTime CreatedAt { get; set; }
}
