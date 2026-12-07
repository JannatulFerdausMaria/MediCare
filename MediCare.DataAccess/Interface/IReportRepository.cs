using MediCare.DataAccess.Models;
using MediCare.Entities;

namespace MediCare.DataAccess.Interface;

/// <summary>
/// Read-only queries for Reports & Analytics (Task 13). Everything is loaded without tracking
/// and filtered in SQL (date range, branches, department, doctor).
/// Also the Branch Manager's branch list (UserBranch) that decides which branches they can see (BR-29).
/// </summary>
public interface IReportRepository
{
    // ---- lists for the filter boxes ----
    Task<List<Branch>> GetBranchesAsync(IReadOnlyCollection<int>? branchIds);
    Task<List<Department>> GetDepartmentsAsync(IReadOnlyCollection<int>? branchIds);
    Task<List<Doctor>> GetDoctorsAsync(IReadOnlyCollection<int>? branchIds, int? departmentId);

    // ---- report data ----
    // Appointments whose slot date is in the period.
    Task<List<AppointmentRow>> GetAppointmentsAsync(ReportQuery query);

    // Finalized invoices. finalizedInPeriodOnly = false: every finalized invoice up to the "To" date (for outstanding).
    Task<List<InvoiceRow>> GetFinalizedInvoicesAsync(ReportQuery query, bool finalizedInPeriodOnly);

    // Successful payments (money received in the period) and completed refunds (approved in the period).
    Task<List<MoneyRow>> GetPaymentsAsync(ReportQuery query);
    Task<List<MoneyRow>> GetRefundsAsync(ReportQuery query);

    // Feedback given in the period. Feedback without an appointment has no branch: shown to the admin only.
    Task<List<FeedbackRow>> GetFeedbackAsync(ReportQuery query, int? rating, string? category);

    // ---- admin home dashboard ----
    Task<AdminCounts> GetAdminCountsAsync(DateTime now);
    Task<List<AppointmentRow>> GetRecentAppointmentsAsync(int count);
    Task<List<AuditLog>> GetRecentAuditAsync(int count);

    // ---- branch scope (UserBranch) ----
    Task<List<int>> GetActiveBranchIdsAsync(string userId);
    Task<List<UserBranch>> GetUserBranchesAsync(IReadOnlyCollection<string> userIds);
    Task<UserBranch?> FindUserBranchAsync(string userId, int branchId);   // tracked
    Task<bool> BranchExistsAsync(int branchId);

    void Add(UserBranch userBranch);
    void Add(AuditLog auditLog);
    Task SaveAsync();
}
