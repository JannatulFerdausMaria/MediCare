using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// One dashboard per role (Task 19). Read-only numbers for today.
/// </summary>
public interface IRoleDashboardFacade
{
    Task<DoctorDashboardModel> GetDoctorAsync(string userId);
    Task<NurseDashboardModel> GetNurseAsync(string userId);
    Task<ReceptionDashboardModel> GetReceptionAsync(string userId);
    Task<AccountsDashboardModel> GetAccountsAsync(string userId);
    Task<BranchDashboardModel> GetBranchAsync(string userId);
}
