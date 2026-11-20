using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DepartmentSpecialty in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class DepartmentSpecialty
{
    public int DepartmentId { get; set; }
    public int SpecialtyId { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(DepartmentId))]
    public virtual Department Department { get; set; } = null!;

    [ForeignKey(nameof(SpecialtyId))]
    public virtual Specialty Specialty { get; set; } = null!;
}
