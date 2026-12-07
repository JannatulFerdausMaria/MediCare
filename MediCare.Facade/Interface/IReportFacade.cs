using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Facade.Interface;

/// <summary>
/// Reports & Analytics (Task 13, FR-56, FR-57, BR-29).
/// Every method takes the user's ReportScope, so a Branch Manager only ever gets their own branches.
/// </summary>
public interface IReportFacade
{
    // Which branches this user can see. isAdmin = System Administrator (all branches).
    Task<ReportScope> GetScopeAsync(string userId, bool isAdmin);

    // Fixes the dates (default last 30 days, max 366 days) and drops a branch the user cannot see.
    ReportFilter Normalize(ReportFilter? filter, ReportScope scope);

    // Branch-wise dashboard: totals, branch / department / doctor tables, day-by-day and chart data.
    Task<ReportDashboard> GetDashboardAsync(ReportFilter filter, ReportScope scope);

    // Patient feedback analysis (FR-60).
    Task<FeedbackReport> GetFeedbackReportAsync(ReportFilter filter, ReportScope scope);

    // Builds one report as a table (for CSV / PDF). report = ReportType value.
    Task<ReportTable?> BuildTableAsync(string report, ReportFilter filter, ReportScope scope);

    byte[] ToCsv(ReportTable table);
    byte[] ToPdf(ReportTable table, string generatedBy);

    // BR-30: every export is written to the AuditLog.
    Task LogExportAsync(string userId, string report, string format, ReportFilter filter, int rows, string? ipAddress);

    // Admin home dashboard with real numbers.
    Task<AdminDashboard> GetAdminDashboardAsync();

    // ---- Branch Manager report scope (UserBranch), System Administrator only ----
    Task<List<Branch>> GetAllBranchesAsync();
    Task<List<BranchAccessRow>> GetBranchAccessAsync(IReadOnlyCollection<ApplicationUser> managers);
    Task<SimpleResult> GiveBranchAsync(string managerUserId, int branchId, string adminUserId, string? ipAddress);
    Task<SimpleResult> RemoveBranchAsync(string managerUserId, int branchId, string adminUserId, string? ipAddress);
}
