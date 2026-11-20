using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.QueueToken in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class QueueToken
{
    [Key]
    public long QueueTokenId { get; set; }
    public long? AppointmentId { get; set; }
    public int PatientId { get; set; }
    public int DoctorBranchDepartmentId { get; set; }
    public DateTime TokenDate { get; set; }
    public int TokenNumber { get; set; }
    [Required]
    [StringLength(20)]
    public string Priority { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime? CalledAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(AppointmentId))]
    public virtual Appointment? Appointment { get; set; }

    [ForeignKey(nameof(DoctorBranchDepartmentId))]
    public virtual DoctorBranchDepartment DoctorBranchDepartment { get; set; } = null!;

    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;
}
