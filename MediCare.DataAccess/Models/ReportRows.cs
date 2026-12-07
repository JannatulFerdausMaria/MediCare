namespace MediCare.DataAccess.Models;

/// <summary>
/// Filter for the report queries (Task 13). Dates are whole days: From 00:00 up to the end of To.
/// BranchIds = null means every branch (System Administrator). An empty list means no branch at all.
/// </summary>
public class ReportQuery
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public IReadOnlyCollection<int>? BranchIds { get; set; }
    public int? DepartmentId { get; set; }
    public int? DoctorId { get; set; }

    public DateTime Start => From.Date;
    public DateTime End => To.Date.AddDays(1);   // exclusive
}

/// <summary>One appointment, flat (no tracking), with its branch, department and doctor.</summary>
public class AppointmentRow
{
    public long AppointmentId { get; set; }
    public string AppointmentNo { get; set; } = string.Empty;
    public DateTime SlotDate { get; set; }
    public TimeSpan StartTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string AppointmentType { get; set; } = string.Empty;
    public string BookingSource { get; set; } = string.Empty;
    public decimal ConsultationFee { get; set; }
    public DateTime CreatedAt { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientNo { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public int DepartmentId { get; set; }
    public string DepartmentName { get; set; } = string.Empty;
    public int DoctorId { get; set; }
    public string DoctorName { get; set; } = string.Empty;
}

/// <summary>
/// One finalized invoice with the money received and given back on it.
/// Department / doctor come from the invoice's appointment (empty when the invoice has no appointment).
/// </summary>
public class InvoiceRow
{
    public long InvoiceId { get; set; }
    public string InvoiceNo { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime FinalizedAt { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? DoctorId { get; set; }
    public string? DoctorName { get; set; }
    public decimal Subtotal { get; set; }
    public decimal Discount { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; }

    // All successful payments / completed refunds on this invoice (any date).
    public decimal Paid { get; set; }
    public decimal Refunded { get; set; }

    // Same rule as the invoice screen (BR-19).
    public decimal Outstanding => Math.Max(0, Total - Paid + Refunded);
}

/// <summary>Money in (Successful payment) or money out (Completed refund).</summary>
public class MoneyRow
{
    public long Id { get; set; }               // PaymentId or RefundId
    public bool IsRefund { get; set; }
    public DateTime At { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = string.Empty;
    public string InvoiceNo { get; set; } = string.Empty;
    public string PatientName { get; set; } = string.Empty;
    public int BranchId { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? DoctorId { get; set; }
    public string? DoctorName { get; set; }
}

/// <summary>One patient feedback with the visit it belongs to.</summary>
public class FeedbackRow
{
    public long FeedbackId { get; set; }
    public DateTime CreatedAt { get; set; }
    public int Rating { get; set; }
    public string? Category { get; set; }
    public string? Comment { get; set; }
    public string PatientName { get; set; } = string.Empty;
    public string PatientNo { get; set; } = string.Empty;
    public string? AppointmentNo { get; set; }
    public DateTime? VisitDate { get; set; }
    public int? BranchId { get; set; }
    public string? BranchName { get; set; }
    public int? DepartmentId { get; set; }
    public string? DepartmentName { get; set; }
    public int? DoctorId { get; set; }
    public string? DoctorName { get; set; }
}

/// <summary>Numbers for the admin home dashboard.</summary>
public class AdminCounts
{
    public int ActivePatients { get; set; }
    public int ActiveDoctors { get; set; }
    public int ActiveBranches { get; set; }
    public int TotalBranches { get; set; }
    public int TodayAppointments { get; set; }
    public int TodayCompleted { get; set; }
    public int PendingHolds { get; set; }
    public int UpcomingConfirmed { get; set; }
    public decimal TodayRevenue { get; set; }
    public decimal TodayCollection { get; set; }
    public int DiscountApprovals { get; set; }
    public int RefundRequests { get; set; }
    public int FailedNotifications { get; set; }
}
