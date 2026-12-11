using MediCare.DataAccess.Models;

namespace MediCare.Facade.Models;

/// <summary>
/// Branch scope of a dashboard (Task 19).
/// Branch Manager: only their branches (none given = nothing to show).
/// Other staff: their branches when they have any, otherwise all branches.
/// </summary>
public class DashboardScope
{
    public IReadOnlyCollection<int>? BranchIds { get; set; }
    public List<string> BranchNames { get; set; } = new();
    public bool HasNoBranch { get; set; }

    public string BranchText => BranchIds is null ? "All branches" : string.Join(", ", BranchNames);
}

public class DoctorDashboardModel
{
    public DashboardScope Scope { get; set; } = new();
    public bool IsLinked { get; set; }
    public string? DoctorName { get; set; }
    public int TodayAppointments { get; set; }
    public int Waiting { get; set; }
    public int Called { get; set; }
    public int CompletedToday { get; set; }
    public int OpenConsultations { get; set; }
    public int PendingReferrals { get; set; }
    public List<DashboardQueueRow> NextPatients { get; set; } = new();
}

public class NurseDashboardModel
{
    public DashboardScope Scope { get; set; } = new();
    public int Waiting { get; set; }
    public int Called { get; set; }
    public int CompletedToday { get; set; }
    public int OpenConsultations { get; set; }
    public List<DashboardQueueRow> NextPatients { get; set; } = new();
}

public class ReceptionDashboardModel
{
    public DashboardScope Scope { get; set; } = new();
    public int TodayAppointments { get; set; }
    public int PendingAppointments { get; set; }
    public int CheckedInToday { get; set; }
    public int Waiting { get; set; }
    public int DraftInvoices { get; set; }
    public int UnpaidInvoices { get; set; }
    public List<DashboardAppointmentRow> Appointments { get; set; } = new();
}

public class AccountsDashboardModel
{
    public DashboardScope Scope { get; set; } = new();
    public int PaymentsToday { get; set; }
    public decimal CollectedToday { get; set; }
    public int DraftInvoices { get; set; }
    public int UnpaidInvoices { get; set; }
    public int PartiallyPaidInvoices { get; set; }
    public int PendingDiscounts { get; set; }
    public int RefundRequests { get; set; }
    public int OpenClaims { get; set; }
}

public class BranchDashboardModel
{
    public DashboardScope Scope { get; set; } = new();
    public int TodayAppointments { get; set; }
    public int Waiting { get; set; }
    public int CompletedToday { get; set; }
    public int PendingLeave { get; set; }
    public int PendingDiscounts { get; set; }
    public int RefundRequests { get; set; }
    public int PaymentsToday { get; set; }
    public decimal CollectedToday { get; set; }
    public List<DashboardAppointmentRow> Appointments { get; set; } = new();
}
