using MediCare.Entities;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Data for the shared filter row (Views/Report/_ReportFilter.cshtml).
/// </summary>
public class ReportFilterViewModel
{
    public string Action { get; set; } = "Index";
    public ReportFilter Filter { get; set; } = new();
    public bool AllBranches { get; set; }
    public bool ShowFeedbackFields { get; set; }
    public List<Branch> Branches { get; set; } = new();
    public List<Department> Departments { get; set; } = new();
    public List<Doctor> Doctors { get; set; } = new();
}
