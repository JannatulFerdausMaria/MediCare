using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Referral in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Referral
{
    [Key]
    public long ReferralId { get; set; }
    [Required]
    [StringLength(40)]
    public string ReferralNo { get; set; } = string.Empty;
    public int PatientId { get; set; }
    public int FromDoctorId { get; set; }
    public int? ToDoctorId { get; set; }
    public int? FromDoctorBranchDepartmentId { get; set; }
    public int? ToDoctorBranchDepartmentId { get; set; }
    public long? ConsultationId { get; set; }
    [Required]
    [StringLength(1000)]
    public string Reason { get; set; } = string.Empty;
    public string? ClinicalSummary { get; set; }
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = string.Empty;
    public DateTime? AccessExpiresAt { get; set; }
    public DateTime CreatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(ConsultationId))]
    public virtual Consultation? Consultation { get; set; }

    [ForeignKey(nameof(FromDoctorBranchDepartmentId))]
    public virtual DoctorBranchDepartment? FromDoctorBranchDepartment { get; set; }

    [ForeignKey(nameof(FromDoctorId))]
    public virtual Doctor FromDoctor { get; set; } = null!;

    [ForeignKey(nameof(PatientId))]
    public virtual Patient Patient { get; set; } = null!;

    [ForeignKey(nameof(ToDoctorBranchDepartmentId))]
    public virtual DoctorBranchDepartment? ToDoctorBranchDepartment { get; set; }

    [ForeignKey(nameof(ToDoctorId))]
    public virtual Doctor? ToDoctor { get; set; }
}
