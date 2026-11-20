using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.ApplicationUser in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class ApplicationUser
{
    [Key]
    [Required]
    [StringLength(450)]
    public string Id { get; set; } = string.Empty;
    [Required]
    [StringLength(256)]
    public string UserName { get; set; } = string.Empty;
    [EmailAddress]
    [Required]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;
    [Required]
    [StringLength(20)]
    public string PhoneNumber { get; set; } = string.Empty;
    [Required]
    public string PasswordHash { get; set; } = string.Empty;
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;
    [StringLength(500)]
    public string? ProfileImage { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    [StringLength(256)]
    public string? NormalizedUserName { get; set; }
    [StringLength(256)]
    public string? NormalizedEmail { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public string? SecurityStamp { get; set; }
    public string? ConcurrencyStamp { get; set; }
    public DateTimeOffset? LockoutEnd { get; set; }
    public bool LockoutEnabled { get; set; }
    public int AccessFailedCount { get; set; }

    // Navigation properties (relationships follow MediCareDB foreign keys)
    public virtual ICollection<AIInteractionLog> AIInteractionLogs { get; set; } = new List<AIInteractionLog>();

    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public virtual ICollection<AppointmentStatusHistory> AppointmentStatusHistories { get; set; } = new List<AppointmentStatusHistory>();

    public virtual ICollection<ClinicalNote> ApprovedByClinicalNotes { get; set; } = new List<ClinicalNote>();

    public virtual ICollection<ClinicalNote> AuthorClinicalNotes { get; set; } = new List<ClinicalNote>();

    public virtual ICollection<Doctor> Doctors { get; set; } = new List<Doctor>();

    public virtual ICollection<DoctorBranchDepartment> DoctorBranchDepartments { get; set; } = new List<DoctorBranchDepartment>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Patient> Patients { get; set; } = new List<Patient>();

    public virtual ICollection<Refund> ApprovedByRefunds { get; set; } = new List<Refund>();

    public virtual ICollection<Refund> RequestedByRefunds { get; set; } = new List<Refund>();

    public virtual ICollection<ScheduleException> ScheduleExceptions { get; set; } = new List<ScheduleException>();

    public virtual ICollection<SystemSetting> SystemSettings { get; set; } = new List<SystemSetting>();

    public virtual ICollection<UserBranch> AssignedByUserBranches { get; set; } = new List<UserBranch>();

    public virtual ICollection<UserBranch> UserUserBranches { get; set; } = new List<UserBranch>();

    public virtual ICollection<UserClaim> UserClaims { get; set; } = new List<UserClaim>();

    public virtual ICollection<UserLogin> UserLogins { get; set; } = new List<UserLogin>();

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();

    public virtual ICollection<UserToken> UserTokens { get; set; } = new List<UserToken>();

    public virtual ICollection<VitalSign> VitalSigns { get; set; } = new List<VitalSign>();
}
