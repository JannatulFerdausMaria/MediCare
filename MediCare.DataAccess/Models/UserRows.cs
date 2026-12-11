namespace MediCare.DataAccess.Models;

/// <summary>
/// One user on the User Management list (Task 19). Passwords are never read.
/// </summary>
public class UserRow
{
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public List<string> Roles { get; set; } = new();
    public string? DoctorName { get; set; }
    public List<string> Branches { get; set; } = new();

    public bool IsLockedOut => LockoutEnd.HasValue && LockoutEnd.Value > DateTimeOffset.UtcNow;
}

/// <summary>
/// One queue token on a role dashboard (Task 19).
/// </summary>
public class DashboardQueueRow
{
    public long QueueTokenId { get; set; }
    public int TokenNumber { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// One appointment on a role dashboard (Task 19).
/// </summary>
public class DashboardAppointmentRow
{
    public long AppointmentId { get; set; }
    public string AppointmentNo { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public TimeSpan StartTime { get; set; }
    public string Status { get; set; } = string.Empty;
}
