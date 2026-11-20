using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Doctor in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Doctor
{
    [Key]
    public int DoctorId { get; set; }
    [Required]
    [StringLength(20)]
    public string DoctorCode { get; set; } = string.Empty;
    [StringLength(450)]
    public string? UserId { get; set; }
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;
    [Required]
    [StringLength(50)]
    public string RegistrationNumber { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string Gender { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    [Phone]
    [Required]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;
    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; set; }
    [Required]
    [StringLength(300)]
    public string Qualification { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
    [Column(TypeName = "decimal(10, 2)")]
    public decimal ConsultationFee { get; set; }
    [StringLength(1000)]
    public string? Bio { get; set; }
    [StringLength(500)]
    public string? ProfileImage { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser? User { get; set; }

    public virtual ICollection<Consultation> Consultations { get; set; } = new List<Consultation>();

    public virtual ICollection<DoctorBranchDepartment> DoctorBranchDepartments { get; set; } = new List<DoctorBranchDepartment>();

    public virtual ICollection<DoctorSpecialty> DoctorSpecialties { get; set; } = new List<DoctorSpecialty>();

    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();

    public virtual ICollection<Referral> FromReferrals { get; set; } = new List<Referral>();

    public virtual ICollection<Referral> ToReferrals { get; set; } = new List<Referral>();
}
