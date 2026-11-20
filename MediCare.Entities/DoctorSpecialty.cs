using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.DoctorSpecialty in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class DoctorSpecialty
{
    public int DoctorId { get; set; }
    public int SpecialtyId { get; set; }
    public bool IsPrimary { get; set; }
    public DateTime AssignedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(DoctorId))]
    public virtual Doctor Doctor { get; set; } = null!;

    [ForeignKey(nameof(SpecialtyId))]
    public virtual Specialty Specialty { get; set; } = null!;
}
