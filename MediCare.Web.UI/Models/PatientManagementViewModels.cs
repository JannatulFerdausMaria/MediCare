using System.ComponentModel.DataAnnotations;
using MediCare.Facade.Models;

namespace MediCare.Web.UI.Models;

/// <summary>
/// Patient Management (Task 23): register / edit form.
/// </summary>
public class PatientFormViewModel
{
    // 0 = new patient.
    public int PatientId { get; set; }
    public string? PatientNo { get; set; }
    public bool HasLogin { get; set; }

    // Base64 RowVersion of the record when the form was opened (edit only).
    public string? RowVersion { get; set; }

    [Required, StringLength(150)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required, Phone, StringLength(20)]
    public string Phone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select gender.")]
    public string Gender { get; set; } = string.Empty;

    [DataType(DataType.Date)]
    [Display(Name = "Date of Birth")]
    public DateTime? DateOfBirth { get; set; }

    [EmailAddress, StringLength(150)]
    public string? Email { get; set; }

    [StringLength(5)]
    [Display(Name = "Blood Group")]
    public string? BloodGroup { get; set; }

    [StringLength(500)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [StringLength(150)]
    [Display(Name = "Guardian Name")]
    public string? GuardianName { get; set; }

    [Phone, StringLength(20)]
    [Display(Name = "Guardian Phone")]
    public string? GuardianPhone { get; set; }

    [StringLength(20)]
    [Display(Name = "Emergency Contact")]
    public string? EmergencyContact { get; set; }

    // Other records that may be the same person. Shown before saving.
    public List<DuplicateMatch> Matches { get; set; } = new();

    // Ticked when staff checked the list and still want to save (for example a family member on the same phone).
    public bool ConfirmNotDuplicate { get; set; }

    public bool IsNew => PatientId == 0;

    public PatientDetailsInput ToInput() => new()
    {
        FullName = FullName,
        Phone = Phone,
        Gender = Gender,
        DateOfBirth = DateOfBirth,
        Email = Email,
        BloodGroup = BloodGroup,
        Address = Address,
        City = City,
        GuardianName = GuardianName,
        GuardianPhone = GuardianPhone,
        EmergencyContact = EmergencyContact
    };

    public static PatientFormViewModel From(MediCare.Entities.Patient p) => new()
    {
        PatientId = p.PatientId,
        PatientNo = p.PatientNo,
        HasLogin = p.UserId != null,
        RowVersion = Convert.ToBase64String(p.RowVersion ?? Array.Empty<byte>()),
        FullName = p.FullName,
        Phone = p.Phone,
        Gender = p.Gender,
        DateOfBirth = p.DateOfBirth,
        Email = p.Email,
        BloodGroup = p.BloodGroup,
        Address = p.Address,
        City = p.City,
        GuardianName = p.GuardianName,
        GuardianPhone = p.GuardianPhone,
        EmergencyContact = p.EmergencyContact
    };
}

/// <summary>
/// Merge screen: the preview plus the versions of both records the user saw.
/// </summary>
public class PatientMergeViewModel
{
    public MergePreview Preview { get; set; } = null!;
    public string KeepRowVersion { get; set; } = string.Empty;
    public string DuplicateRowVersion { get; set; } = string.Empty;
}
