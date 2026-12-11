using MediCare.DataAccess.Interface;
using MediCare.Facade.Interface;
using MediCare.Facade.Models;
using MediCare.Framework;

namespace MediCare.Facade.Implementation;

/// <summary>
/// One dashboard per role (Task 19). Only reads data.
/// </summary>
public class RoleDashboardFacade : IRoleDashboardFacade
{
    private const int ListSize = 10;

    private static readonly string[] OpenAppointments =
        { AppointmentStatus.Pending, AppointmentStatus.Confirmed, AppointmentStatus.Completed };

    private static readonly string[] WaitingTokens = { QueueStatus.Waiting, QueueStatus.Called };

    private static readonly string[] OpenClaims =
        { ClaimStatus.Submitted, ClaimStatus.Approved, ClaimStatus.PartiallyApproved };

    private readonly IRoleDashboardRepository _repository;

    public RoleDashboardFacade(IRoleDashboardRepository repository)
    {
        _repository = repository;
    }

    // Branch Manager: only their branches. Other staff: their branches, or all when they have none.
    private async Task<DashboardScope> ScopeAsync(string userId, bool branchRequired)
    {
        var ids = await _repository.GetActiveBranchIdsAsync(userId);

        if (ids.Count == 0)
        {
            return branchRequired
                ? new DashboardScope { BranchIds = Array.Empty<int>(), HasNoBranch = true }
                : new DashboardScope { BranchIds = null };
        }

        return new DashboardScope
        {
            BranchIds = ids,
            BranchNames = await _repository.GetBranchNamesAsync(ids)
        };
    }

    private static int Get(Dictionary<string, int> counts, string key)
        => counts.TryGetValue(key, out var value) ? value : 0;

    public async Task<DoctorDashboardModel> GetDoctorAsync(string userId)
    {
        var model = new DoctorDashboardModel { Scope = await ScopeAsync(userId, branchRequired: false) };
        var doctorId = await _repository.FindDoctorIdAsync(userId);

        // Not linked to a doctor profile yet: the Super Admin must link it in User Management.
        if (!doctorId.HasValue)
            return model;

        var today = DateTime.Today;
        var tokens = await _repository.CountTokensByStatusAsync(today, null, doctorId);

        model.IsLinked = true;
        model.DoctorName = await _repository.GetDoctorNameAsync(doctorId.Value);
        model.TodayAppointments = await _repository.CountAppointmentsAsync(today, null, doctorId, OpenAppointments);
        model.Waiting = Get(tokens, QueueStatus.Waiting);
        model.Called = Get(tokens, QueueStatus.Called);
        model.CompletedToday = Get(tokens, QueueStatus.Completed);
        model.OpenConsultations = await _repository.CountConsultationsAsync(null, doctorId, ConsultationStatus.InProgress);
        model.PendingReferrals = await _repository.CountPendingReferralsToDoctorAsync(doctorId.Value, ReferralStatus.Pending);
        model.NextPatients = await _repository.GetQueueAsync(today, null, doctorId, WaitingTokens, ListSize);

        return model;
    }

    public async Task<NurseDashboardModel> GetNurseAsync(string userId)
    {
        var scope = await ScopeAsync(userId, branchRequired: false);
        var today = DateTime.Today;
        var tokens = await _repository.CountTokensByStatusAsync(today, scope.BranchIds, null);

        return new NurseDashboardModel
        {
            Scope = scope,
            Waiting = Get(tokens, QueueStatus.Waiting),
            Called = Get(tokens, QueueStatus.Called),
            CompletedToday = Get(tokens, QueueStatus.Completed),
            OpenConsultations = await _repository.CountConsultationsAsync(scope.BranchIds, null, ConsultationStatus.InProgress),
            NextPatients = await _repository.GetQueueAsync(today, scope.BranchIds, null, WaitingTokens, ListSize)
        };
    }

    public async Task<ReceptionDashboardModel> GetReceptionAsync(string userId)
    {
        var scope = await ScopeAsync(userId, branchRequired: false);
        var today = DateTime.Today;
        var tokens = await _repository.CountTokensByStatusAsync(today, scope.BranchIds, null);
        var invoices = await _repository.CountInvoicesByStatusAsync(scope.BranchIds);

        return new ReceptionDashboardModel
        {
            Scope = scope,
            TodayAppointments = await _repository.CountAppointmentsAsync(today, scope.BranchIds, null, OpenAppointments),
            PendingAppointments = await _repository.CountAppointmentsAsync(today, scope.BranchIds, null,
                new[] { AppointmentStatus.Pending }),
            CheckedInToday = tokens.Values.Sum(),
            Waiting = Get(tokens, QueueStatus.Waiting),
            DraftInvoices = Get(invoices, InvoiceStatus.Draft),
            UnpaidInvoices = Get(invoices, InvoiceStatus.Unpaid) + Get(invoices, InvoiceStatus.PartiallyPaid),
            Appointments = await _repository.GetAppointmentsAsync(today, scope.BranchIds, null,
                new[] { AppointmentStatus.Pending, AppointmentStatus.Confirmed }, ListSize)
        };
    }

    public async Task<AccountsDashboardModel> GetAccountsAsync(string userId)
    {
        var scope = await ScopeAsync(userId, branchRequired: false);
        var invoices = await _repository.CountInvoicesByStatusAsync(scope.BranchIds);
        var payments = await _repository.GetPaymentsAsync(DateTime.Today, scope.BranchIds, PaymentStatus.Successful);

        return new AccountsDashboardModel
        {
            Scope = scope,
            PaymentsToday = payments.Count,
            CollectedToday = payments.Amount,
            DraftInvoices = Get(invoices, InvoiceStatus.Draft),
            UnpaidInvoices = Get(invoices, InvoiceStatus.Unpaid),
            PartiallyPaidInvoices = Get(invoices, InvoiceStatus.PartiallyPaid),
            PendingDiscounts = Get(invoices, InvoiceStatus.PendingApproval),
            RefundRequests = await _repository.CountRefundsAsync(scope.BranchIds, RefundStatus.Requested),
            OpenClaims = await _repository.CountClaimsAsync(scope.BranchIds, OpenClaims)
        };
    }

    public async Task<BranchDashboardModel> GetBranchAsync(string userId)
    {
        var scope = await ScopeAsync(userId, branchRequired: true);
        var model = new BranchDashboardModel { Scope = scope };

        if (scope.HasNoBranch)
            return model;

        var today = DateTime.Today;
        var tokens = await _repository.CountTokensByStatusAsync(today, scope.BranchIds, null);
        var invoices = await _repository.CountInvoicesByStatusAsync(scope.BranchIds);
        var payments = await _repository.GetPaymentsAsync(today, scope.BranchIds, PaymentStatus.Successful);

        model.TodayAppointments = await _repository.CountAppointmentsAsync(today, scope.BranchIds, null, OpenAppointments);
        model.Waiting = Get(tokens, QueueStatus.Waiting) + Get(tokens, QueueStatus.Called);
        model.CompletedToday = Get(tokens, QueueStatus.Completed);
        model.PendingLeave = await _repository.CountLeaveRequestsAsync(scope.BranchIds, ScheduleExceptionStatus.Pending);
        model.PendingDiscounts = Get(invoices, InvoiceStatus.PendingApproval);
        model.RefundRequests = await _repository.CountRefundsAsync(scope.BranchIds, RefundStatus.Requested);
        model.PaymentsToday = payments.Count;
        model.CollectedToday = payments.Amount;
        model.Appointments = await _repository.GetAppointmentsAsync(today, scope.BranchIds, null,
            new[] { AppointmentStatus.Pending, AppointmentStatus.Confirmed }, ListSize);

        return model;
    }
}
