namespace MediCare.DataAccess.Models;

/// <summary>
/// Patient Management (Task 23): the few columns needed to look for duplicate patients.
/// </summary>
public class PatientMatchRow
{
    public int PatientId { get; set; }
    public string PatientNo { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string? Email { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string Gender { get; set; } = string.Empty;
    public bool HasLogin { get; set; }
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// How many records point to one patient (shown on the profile and before a merge).
/// </summary>
public class PatientLinkCounts
{
    public int Appointments { get; set; }
    public int Waitlist { get; set; }
    public int QueueTokens { get; set; }
    public int Consultations { get; set; }
    public int Prescriptions { get; set; }
    public int Referrals { get; set; }
    public int Invoices { get; set; }
    public int InsurancePolicies { get; set; }
    public int Feedbacks { get; set; }
    public int Notifications { get; set; }

    public int Total => Appointments + Waitlist + QueueTokens + Consultations + Prescriptions +
                        Referrals + Invoices + InsurancePolicies + Feedbacks + Notifications;
}

/// <summary>
/// One appointment on a patient's profile.
/// </summary>
public class PatientVisitRow
{
    public long AppointmentId { get; set; }
    public string AppointmentNo { get; set; } = string.Empty;
    public DateTime SlotDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string DoctorName { get; set; } = string.Empty;
    public string DepartmentName { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
}
