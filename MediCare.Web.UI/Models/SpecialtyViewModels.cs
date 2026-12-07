using System.ComponentModel.DataAnnotations;
using MediCare.Entities;

namespace MediCare.Web.UI.Models;

public class SpecialtyFormViewModel
{
    public int SpecialtyId { get; set; }

    [Required, StringLength(30)]
    [Display(Name = "Specialty Code")]
    public string SpecialtyCode { get; set; } = string.Empty;

    [Required, StringLength(150)]
    [Display(Name = "Specialty Name")]
    public string SpecialtyName { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }
}

public class SpecialtyListItem
{
    public Specialty Specialty { get; set; } = null!;
    public int DoctorCount { get; set; }
}

/// <summary>Tick the specialties of one doctor and choose the main one.</summary>
public class DoctorSpecialtiesViewModel
{
    public Doctor Doctor { get; set; } = null!;
    public List<Specialty> Specialties { get; set; } = new();
    public HashSet<int> SelectedIds { get; set; } = new();
    public int? PrimaryId { get; set; }
}
