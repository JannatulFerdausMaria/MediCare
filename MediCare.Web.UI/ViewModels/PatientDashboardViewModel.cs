
namespace MediCare.Web.UI.ViewModels;

public class PatientDashboardViewModel
{
    // Patient Profile
    public string FullName { get; set; } = string.Empty;
    public string PatientNo { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string Phone { get; set; } = string.Empty;

    // Dashboard Statistics
    public int TotalAppointments { get; set; }
    public int UpcomingAppointments { get; set; }
    public int CompletedVisits { get; set; }
    public int ActivePrescriptions { get; set; }

    // Financial Overview
    public decimal OutstandingBalance { get; set; }
}
