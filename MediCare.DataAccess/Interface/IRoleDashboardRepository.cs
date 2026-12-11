using MediCare.DataAccess.Models;

namespace MediCare.DataAccess.Interface;

/// <summary>
/// Read-only numbers for the role dashboards (Task 19).
/// branchIds: null = all branches. doctorId: null = all doctors.
/// </summary>
public interface IRoleDashboardRepository
{
    Task<int?> FindDoctorIdAsync(string userId);
    Task<string?> GetDoctorNameAsync(int doctorId);

    Task<List<int>> GetActiveBranchIdsAsync(string userId);
    Task<List<string>> GetBranchNamesAsync(IReadOnlyCollection<int> branchIds);

    Task<int> CountAppointmentsAsync(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId,
                                     IReadOnlyCollection<string> statuses);

    Task<List<DashboardAppointmentRow>> GetAppointmentsAsync(DateTime day, IReadOnlyCollection<int>? branchIds,
                                                             int? doctorId, IReadOnlyCollection<string> statuses, int take);

    // Today's queue tokens grouped by status (Waiting, Called, Completed ...).
    Task<Dictionary<string, int>> CountTokensByStatusAsync(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId);

    Task<List<DashboardQueueRow>> GetQueueAsync(DateTime day, IReadOnlyCollection<int>? branchIds, int? doctorId,
                                                IReadOnlyCollection<string> statuses, int take);

    Task<int> CountConsultationsAsync(IReadOnlyCollection<int>? branchIds, int? doctorId, string status);

    Task<int> CountPendingReferralsToDoctorAsync(int doctorId, string status);

    Task<Dictionary<string, int>> CountInvoicesByStatusAsync(IReadOnlyCollection<int>? branchIds);

    // Successful payments received on this day: number and total amount.
    Task<(int Count, decimal Amount)> GetPaymentsAsync(DateTime day, IReadOnlyCollection<int>? branchIds, string successStatus);

    Task<int> CountRefundsAsync(IReadOnlyCollection<int>? branchIds, string status);

    Task<int> CountClaimsAsync(IReadOnlyCollection<int>? branchIds, IReadOnlyCollection<string> statuses);

    Task<int> CountLeaveRequestsAsync(IReadOnlyCollection<int>? branchIds, string status);
}
