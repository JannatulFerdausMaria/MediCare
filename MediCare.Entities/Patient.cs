using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace MediCare.Entities;

/// <summary>
/// Entity model mapped to dbo.Patient in MediCareDB.
/// Properties are generated from the uploaded SQL table definition.
/// </summary>
public class Patient
{
    [Key]
    public int PatientId { get; set; }
    [Required]
    [StringLength(30)]
    public string PatientNo { get; set; } = string.Empty;
    [StringLength(450)]
    public string? UserId { get; set; }
    [Required]
    [StringLength(150)]
    public string FullName { get; set; } = string.Empty;
    public DateTime? DateOfBirth { get; set; }
    [Required]
    [StringLength(20)]
    public string Gender { get; set; } = string.Empty;
    [Phone]
    [Required]
    [StringLength(20)]
    public string Phone { get; set; } = string.Empty;
    [EmailAddress]
    [StringLength(150)]
    public string? Email { get; set; }
    [StringLength(5)]
    public string? BloodGroup { get; set; }
    [StringLength(500)]
    public string? Address { get; set; }
    [StringLength(100)]
    public string? City { get; set; }
    [StringLength(150)]
    public string? GuardianName { get; set; }
    [Phone]
    [StringLength(20)]
    public string? GuardianPhone { get; set; }
    [StringLength(20)]
    public string? EmergencyContact { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    [Timestamp]
    public byte[] RowVersion { get; set; } = Array.Empty<byte>();

    // Navigation properties (relationships follow MediCareDB foreign keys)
    [ForeignKey(nameof(UserId))]
    public virtual ApplicationUser? User { get; set; }

    public virtual ICollection<Appointment> Appointments { get; set; } = new List<Appointment>();

    public virtual ICollection<AppointmentWaitlist> AppointmentWaitlists { get; set; } = new List<AppointmentWaitlist>();

    public virtual ICollection<Consultation> Consultations { get; set; } = new List<Consultation>();

    public virtual ICollection<Feedback> Feedbacks { get; set; } = new List<Feedback>();

    public virtual ICollection<InsurancePolicy> InsurancePolicies { get; set; } = new List<InsurancePolicy>();

    public virtual ICollection<Invoice> Invoices { get; set; } = new List<Invoice>();

    public virtual ICollection<Notification> Notifications { get; set; } = new List<Notification>();

    public virtual ICollection<Prescription> Prescriptions { get; set; } = new List<Prescription>();

    public virtual ICollection<QueueToken> QueueTokens { get; set; } = new List<QueueToken>();

    public virtual ICollection<Referral> Referrals { get; set; } = new List<Referral>();
}
