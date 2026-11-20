using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Specialty in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Specialty
{
    [Key]
    public int SpecialtyId { get; set; }
    [Required]
    [StringLength(30)]
    public string SpecialtyCode { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    public string SpecialtyName { get; set; } = string.Empty;
    [StringLength(500)]
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    public virtual ICollection<DepartmentSpecialty> DepartmentSpecialties { get; set; } = new List<DepartmentSpecialty>();

    public virtual ICollection<DoctorSpecialty> DoctorSpecialties { get; set; } = new List<DoctorSpecialty>();
}
